namespace LegacyRenewalApp
{
    public class DiscountService : IDiscountService {
        
       public DiscountResult CalculateDiscount(Customer customer, SubscriptionPlan plan, int seatCount, decimal baseAmount, bool useLoyaltyPoints)
{


    var result = new DiscountResult 
    { 
        Amount = 0m, 
        Notes = "" 
    };


    if (customer.Segment == "Silver")
    {
        result.Amount += baseAmount * 0.05m;
        result.Notes += "silver discount; ";
    }
    else if (customer.Segment == "Gold")
    {
        result.Amount += baseAmount * 0.10m;
        result.Notes += "gold discount; ";
    }
    else if (customer.Segment == "Platinum")
    {
        result.Amount += baseAmount * 0.15m;
        result.Notes += "platinum discount; ";
    }
    else if (customer.Segment == "Education" && plan.IsEducationEligible)
    {
        result.Amount += baseAmount * 0.20m;
        result.Notes += "education discount; ";
    }

    if (customer.YearsWithCompany >= 5)
    {
        result.Amount += baseAmount * 0.07m;
        result.Notes += "long-term loyalty discount; ";
    }
    else if (customer.YearsWithCompany >= 2)
    {
        result.Amount += baseAmount * 0.03m;
        result.Notes += "basic loyalty discount; ";
    }

    if (seatCount >= 50)
    {
        result.Amount += baseAmount * 0.12m;
        result.Notes += "large team discount; ";
    }
    else if (seatCount >= 20)
    {
        result.Amount += baseAmount * 0.08m;
        result.Notes += "medium team discount; ";
    }
    else if (seatCount >= 10)
    {
        result.Amount += baseAmount * 0.04m;
        result.Notes += "small team discount; ";
    }

    if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
    {
        int pointsToUse = customer.LoyaltyPoints > 200 ? 200 : customer.LoyaltyPoints;
        result.Amount += pointsToUse;
        result.Notes += $"loyalty points used: {pointsToUse}; ";
    }

    decimal subtotalAfterDiscount = baseAmount - result.Amount;
    
    if (subtotalAfterDiscount < 300m)
    {

        result.Amount = baseAmount - 300m;
        result.Notes += "minimum discounted subtotal applied; ";
    }


    return result;
}
    }
}