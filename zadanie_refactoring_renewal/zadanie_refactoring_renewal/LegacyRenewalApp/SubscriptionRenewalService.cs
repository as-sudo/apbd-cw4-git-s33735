using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository customerRepository;
        private readonly ISubscriptionPlanRepository subscriptionRepository;
        private readonly IDiscountService discountService;
        private readonly ITaxProvider taxProvider;
        private readonly IBillingService billingService;

        public SubscriptionRenewalService( ICustomerRepository customerRepository, ISubscriptionPlanRepository subscriptionRepository, IDiscountService discountService,
            ITaxProvider taxProvider, IBillingService billingService)
        {
            this.customerRepository = customerRepository;
            this.subscriptionRepository = subscriptionRepository;
            this.discountService = discountService;
            this.taxProvider = taxProvider;
            this.billingService = billingService;
        }

        public RenewalInvoice CreateRenewalInvoice(int customerId, string planCode, int seatCount, string paymentMethod, bool includePremiumSupport, bool useLoyaltyPoints)
        {
            var customer = customerRepository.GetById(customerId);
            var plan = subscriptionRepository.GetByCode(planCode);
            
           decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;
            
           var discountResult = discountService.CalculateDiscount(customer, plan, seatCount, baseAmount, useLoyaltyPoints);
           decimal subtotal = baseAmount - discountResult.Amount;


           decimal supportFee = includePremiumSupport ? 500m : 0m;
           decimal paymentFee = paymentMethod == "CreditCard" ? subtotal * 0.02m : 0m; 

           decimal amountBeforeTax = subtotal + supportFee + paymentFee;
           decimal taxRate = taxProvider.liczPodatki(customer.Country);
           decimal taxAmount = amountBeforeTax * taxRate;

           
           var invoice = new RenewalInvoice
           {InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customer.Id}",
        GeneratedAt = DateTime.UtcNow,
        CustomerName = customer.FullName,
        PlanCode = planCode,        
        SeatCount = seatCount,      
        PaymentMethod = paymentMethod,
        BaseAmount = baseAmount,
        DiscountAmount = discountResult.Amount,
        SupportFee = supportFee,     
        PaymentFee = paymentFee,  
        TaxAmount = taxAmount,
        FinalAmount = amountBeforeTax + taxAmount,
        Notes = discountResult.Notes};
             
        
    

    

            billingService.SaveInvoice(invoice);
            return invoice;
        }
    }
}