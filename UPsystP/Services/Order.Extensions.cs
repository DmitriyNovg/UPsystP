using System.Linq;

namespace UPsystP
{
    // Расширение автогенерируемого класса Order для удобной привязки в XAML
    public partial class Order
    {
        // Получаем артикул первого товара в заказе (для отображения в таблице)
        public string DisplayArticle
        {
            get
            {
                if (this.Order_Item != null && this.Order_Item.Any())
                {
                    return this.Order_Item.FirstOrDefault().article;
                }
                return "—";
            }
        }

        // Получаем полный адрес пункта выдачи в читаемом формате
        public string DisplayPickupAddress
        {
            get
            {
                if (this.Pickup_Point != null)
                {
                    return $"г. {this.Pickup_Point.city}, ул. {this.Pickup_Point.street}, д. {this.Pickup_Point.building}";
                }
                return "—";
            }
        }
    }
}