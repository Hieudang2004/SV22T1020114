using SV22T1020114.Models.Catalog;

namespace SV22T1020114.Shop.Controllers
{
    internal class ProductDetailController
    {
        public ProductDetailController()
        {
        }

        public Product Product { get; set; }
        public List<ProductAttribute> Attributes { get; set; }
        public List<ProductPhoto> Photos { get; set; }
    }
}