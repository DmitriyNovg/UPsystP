using System.Linq;

namespace UPsystP
{
    public partial class Product
    {
        public int DisplayQuantity
        {
            get
            {
                if (this.Product_Stock != null && this.Product_Stock.Any())
                {
                    return this.Product_Stock.Sum(s => s.quantity);
                }
                return 0;
            }
        }
    }
}