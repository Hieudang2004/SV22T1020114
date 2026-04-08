using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Sales;
using SV22T1020114.Shop;

namespace SV22T1020114.Shop.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        public IActionResult Index()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Add(int id, int quantity = 1)
        {
            try
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product == null) return RedirectToAction("Index");

                var item = new OrderDetailViewInfo
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Quantity = Math.Max(1, quantity),
                    SalePrice = product.Price
                };

                ShoppingCartService.AddCartItem(item);

                if (Request.Headers.TryGetValue("X-Requested-With", out var headerValue) &&
                    headerValue == "XMLHttpRequest")
                {
                    var cart = ShoppingCartService.GetShoppingCart();
                    return Json(new { success = true, itemCount = cart?.Count ?? 0 });
                }

                return RedirectToAction("Index");

                }catch (Exception ex)
            {
                return RedirectToAction("Index");
            }
        }
        public IActionResult Update(int id, int quantity)
        {
            var item = ShoppingCartService.GetCartItem(id);
            if (item != null)
            {
                ShoppingCartService.UpdateCartItem(id, quantity, item.SalePrice);
            }

            return RedirectToAction("Index");
        }

        public IActionResult Remove(int id)
        {
            ShoppingCartService.RemoveCartItem(id);
            return RedirectToAction("Index");
        }

        public IActionResult Checkout()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return RedirectToAction("Index");

            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(string Province ,string DeliveryAddress)
        {
            try { 
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return RedirectToAction("Index");

            var userData = User.GetUserData();
            if (userData == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int customerID = int.Parse(userData.UserId);

            int orderID = await SalesDataService.CreateOrderAsync(customerID,Province , DeliveryAddress, cart);

            ShoppingCartService.ClearCart();

            return RedirectToAction("Success", new { id = orderID });
            }catch (Exception ex)
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận. Vui lòng thử lại sau.");
                return RedirectToAction("Checkout");
            }
        }

        public IActionResult Success(int id)
        {
            ViewBag.OrderID = id;
            return View();
        }
    }
}

