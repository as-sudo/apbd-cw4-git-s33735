using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class SubscriptionPlanRepository : ISubscriptionPlanRepository
    {
        private static readonly Dictionary<string, SubscriptionPlan> Database = new Dictionary<string, SubscriptionPlan>
        {
            { "START", new SubscriptionPlan { Code = "START", MonthlyPricePerSeat = 49m, SetupFee = 120m } },
            { "PRO", new SubscriptionPlan { Code = "PRO", MonthlyPricePerSeat = 89m, SetupFee = 180m, IsEducationEligible = true } },
            { "ENTERPRISE", new SubscriptionPlan { Code = "ENTERPRISE", MonthlyPricePerSeat = 149m, SetupFee = 300m } }
        };

        public SubscriptionPlan GetByCode(string code)
        {
            string normalized = code.ToUpperInvariant();
            if (Database.ContainsKey(normalized)) return Database[normalized];
            throw new ArgumentException($"Plan {code} not found");
        }
    }
}