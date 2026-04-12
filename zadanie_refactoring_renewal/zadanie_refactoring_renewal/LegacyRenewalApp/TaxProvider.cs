using System.Runtime.InteropServices;

namespace LegacyRenewalApp
{
    public class TaxProvider : ITaxProvider
    {
         decimal taxRate = 0.20m;

        public decimal liczPodatki(string kraj)
        {

            if (kraj == "Poland")
            {
               return  0.23m;
            }
            else if (kraj == "Germany")
            {
                return  0.19m;
            }
            else if (kraj == "Czech Republic")
            {
               return   0.21m;
            }
            else if (kraj  == "Norway")
            {
            return   0.25m;
            }
           
           return 0.2m;


        }
    }
}