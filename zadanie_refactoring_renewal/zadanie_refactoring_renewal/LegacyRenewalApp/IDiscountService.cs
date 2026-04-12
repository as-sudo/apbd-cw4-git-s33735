using System.Reflection.Metadata.Ecma335;

namespace LegacyRenewalApp
{
    public interface IDiscountService
    {


       DiscountResult CalculateDiscount(Customer customer, SubscriptionPlan plan, int seatCount, decimal baseAmount, bool useLoyaltyPoints);
      
    }
}