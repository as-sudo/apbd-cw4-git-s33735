using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ClinicApi.DTOs;
using System.Data;

namespace ClinicApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AppointmentsController : ControllerBase
{
    private readonly string _connectionString;

    public AppointmentsController(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
                            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }


    [HttpGet]
    public async Task<IActionResult> GetAppointments([FromQuery] string? status, [FromQuery] string? patientLastName)
    {
        var appointments = new List<AppointmentListDto>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"SELECT 
                        a.IdAppointment, 
                        a.AppointmentDate, 
                        a.Status, 
                        p.FirstName + ' ' + p.LastName AS PatientFullName
                    FROM Appointments a
                    JOIN Patients p ON a.IdPatient = p.IdPatient
                    WHERE (@Status IS NULL OR a.Status = @Status)
                      AND (@PatientLastName IS NULL OR p.LastName LIKE @PatientLastName + '%')
                    ORDER BY a.AppointmentDate";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Status", (object?)status ?? DBNull.Value);
        command.Parameters.AddWithValue("@PatientLastName", (object?)patientLastName ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            appointments.Add(new AppointmentListDto
            {
                IdAppointment = reader.GetInt32(0),
                AppointmentDate = reader.GetDateTime(1),
                Status = reader.GetString(2),
                PatientFullName = reader.GetString(3)
            });
        }

        return Ok(appointments);
    }

 
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointmentById(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"SELECT 
                a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, 
                p.FirstName + ' ' + p.LastName, p.Email, p.PhoneNumber, -- Zmienione z Phone na PhoneNumber
                d.FirstName + ' ' + d.LastName, d.LicenseNumber        -- Zmienione z LicenseNum na LicenseNumber
            FROM Appointments a
            JOIN Patients p ON a.IdPatient = p.IdPatient
            JOIN Doctors d ON a.IdDoctor = d.IdDoctor
            WHERE a.IdAppointment = @id";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return Ok(new AppointmentDetailsDto
            {
                IdAppointment = reader.GetInt32(0),
                AppointmentDate = reader.GetDateTime(1),
                Status = reader.GetString(2),
                Reason = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                PatientFullName = reader.GetString(4),
                PatientEmail = reader.GetString(5),
                PatientPhone = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                DoctorFullName = reader.GetString(7),
                DoctorLicenseNum = reader.GetString(8)
            });
        }

        return NotFound(new ErrorResponseDto { Message = "Nie znaleziono wizyty o podanym ID." });
    }

 
    [HttpPost]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequestDto dto)
    {
 
        if (dto.AppointmentDate <= DateTime.Now)
            return BadRequest(new ErrorResponseDto { Message = "Data wizyty musi być w przyszłości." });

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

   
        var checkActiveSql = @"
            SELECT 
                (SELECT IsActive FROM Patients WHERE IdPatient = @pId) AS PatientActive,
                (SELECT IsActive FROM Doctors WHERE IdDoctor = @dId) AS DoctorActive";
        
        await using var checkCmd = new SqlCommand(checkActiveSql, connection);
        checkCmd.Parameters.AddWithValue("@pId", dto.IdPatient);
        checkCmd.Parameters.AddWithValue("@dId", dto.IdDoctor);

        using (var reader = await checkCmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                if (reader.IsDBNull(0) || Convert.ToInt32(reader[0]) == 0) 
                    return BadRequest(new ErrorResponseDto { Message = "Pacjent nie istnieje lub jest nieaktywny." });
                if (reader.IsDBNull(1) || Convert.ToInt32(reader[1]) == 0) 
                    return BadRequest(new ErrorResponseDto { Message = "Lekarz nie istnieje lub jest nieaktywny." });
            }
        }

 
 
        var conflictSql = "SELECT COUNT(*) FROM Appointments WHERE IdDoctor = @dId AND AppointmentDate = @date AND Status != 'Cancelled'";
        await using var conflictCmd = new SqlCommand(conflictSql, connection);
        conflictCmd.Parameters.AddWithValue("@dId", dto.IdDoctor);
        conflictCmd.Parameters.AddWithValue("@date", dto.AppointmentDate);
   

            if ((await conflictCmd.ExecuteScalarAsync() as int? ?? 0) > 0)
        {
            return Conflict(new ErrorResponseDto { Message = "Lekarz ma już wizytę w tym terminiy." });
        }


   
        var insertSql = @"
        INSERT INTO Appointments (IdPatient, IdDoctor, AppointmentDate, Status, Reason)
        VALUES (@pId, @dId, @date, 'Scheduled', @reason); -- Tu wpisujemy status ręcznie
        SELECT SCOPE_IDENTITY();";

        await using var insertCmd = new SqlCommand(insertSql, connection);
        insertCmd.Parameters.AddWithValue("@pId", dto.IdPatient);
        insertCmd.Parameters.AddWithValue("@dId", dto.IdDoctor);
        insertCmd.Parameters.AddWithValue("@date", dto.AppointmentDate);
        insertCmd.Parameters.AddWithValue("@reason", (object?)dto.Reason ?? DBNull.Value);

        var newId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
        return CreatedAtAction(nameof(GetAppointmentById), new { id = newId }, new { id = newId, Message = "Wizyta zarezerwowana." });
    }


    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAppointment(int id, [FromBody] UpdateAppointmentRequestDto dto)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

 
        var currentSql = "SELECT Status, AppointmentDate, IdDoctor FROM Appointments WHERE IdAppointment = @id";
        await using var currentCmd = new SqlCommand(currentSql, connection);
        currentCmd.Parameters.AddWithValue("@id", id);

        string currentStatus;
        DateTime currentDate;
        int doctorId;

        using (var reader = await currentCmd.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return NotFound(new ErrorResponseDto { Message = "Wizyta nie istnieje." });
            currentStatus = reader.GetString(0);
            currentDate = reader.GetDateTime(1);
            doctorId = reader.GetInt32(2);
        }


        if (currentStatus == "Completed" && dto.AppointmentDate != currentDate)
            return BadRequest(new ErrorResponseDto { Message = "Nie można zmienić daty zakończonej wizyty." });

  
        if (dto.AppointmentDate != currentDate)
        {
            var conflictSql = "SELECT COUNT(*) FROM Appointments WHERE IdDoctor = @dId AND AppointmentDate = @date AND IdAppointment != @id AND Status != 'Cancelled'";
            await using var conflictCmd = new SqlCommand(conflictSql, connection);
            conflictCmd.Parameters.AddWithValue("@dId", doctorId);
            conflictCmd.Parameters.AddWithValue("@date", dto.AppointmentDate);
            conflictCmd.Parameters.AddWithValue("@id", id);

           if ((await conflictCmd.ExecuteScalarAsync() as int? ?? 0) > 0)
            {
                return Conflict(new ErrorResponseDto { Message = "Nowy termin jest już zajęty." });
            }
        }

        var updateSql = "UPDATE Appointments SET AppointmentDate = @date, Status = @status, Reason = @reason WHERE IdAppointment = @id";
        await using var updateCmd = new SqlCommand(updateSql, connection);
        updateCmd.Parameters.AddWithValue("@date", dto.AppointmentDate);
        updateCmd.Parameters.AddWithValue("@status", dto.Status);
        updateCmd.Parameters.AddWithValue("@reason", (object?)dto.Reason ?? DBNull.Value);
        updateCmd.Parameters.AddWithValue("@id", id);

        await updateCmd.ExecuteNonQueryAsync();
        return NoContent();
    }


    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAppointment(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var statusSql = "SELECT Status FROM Appointments WHERE IdAppointment = @id";
        await using var statusCmd = new SqlCommand(statusSql, connection);
        statusCmd.Parameters.AddWithValue("@id", id);
        
        var status = await statusCmd.ExecuteScalarAsync() as string;
        if (status == null) return NotFound();
        if (status == "Completed") 
            return Conflict(new ErrorResponseDto { Message = "Nie można usunąć wizyty o statusie 'Completed'." });

        var deleteSql = "DELETE FROM Appointments WHERE IdAppointment = @id";
        await using var deleteCmd = new SqlCommand(deleteSql, connection);
        deleteCmd.Parameters.AddWithValue("@id", id);
        await deleteCmd.ExecuteNonQueryAsync();

        return NoContent();
    }
}