using Microsoft.AspNetCore.Mvc;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Catalog;


namespace SV22T1020114.Shop.Controllers
{
    public class ProductController : Controller
    {
        /// <summary>
        /// Trang chính (chỉ load form)
        /// </summary>
        public async Task<IActionResult> Index(ProductSearchInput input)
        {
            try
            {
                if (input.Page <= 0)
                    input.Page = 1;

                if (input.PageSize <= 0)
                    input.PageSize = ApplicationContext.PageSize;

                var data = await CatalogDataService.ListProductsAsync(input);

                return View(data);
            }
            catch (Exception ex)
            {
                return RedirectToAction("Index", "Home");
            }
        }
        /// <summary>
        /// Tìm kiếm (AJAX trả về partial view)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            try
            {
                if (input.PageSize <= 0)
                    input.PageSize = ApplicationContext.PageSize;

                if (input.Page <= 0)
                    input.Page = 1;
                var data = await CatalogDataService.ListProductsAsync(input);
                return View(data);
            }
            catch (Exception ex)
            {
                return RedirectToAction("Index", "Home");
            }
        }
        public async Task<IActionResult> Hot()
        {
            try
            {
                var input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 12
                };

                var data = await CatalogDataService.ListProductsAsync(input);

                var hot = data.DataItems
                    .OrderByDescending(x => x.Price)
                    .Take(12)
                    .ToList();

                return PartialView("ProductList", hot);
            }
            catch (Exception ex)
            {
                return PartialView("ProductList", new List<Product>());
            }
        }
        public async Task<IActionResult> Suggest()
        {
            try
            {
                var input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 12
                };

                var data = await CatalogDataService.ListProductsAsync(input);

                return PartialView("ProductList", data.DataItems);
            }
            catch (Exception ex)
            {
                return PartialView("ProductList", new List<Product>());
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product == null)
                    return RedirectToAction("Index");

                var attributes = await CatalogDataService.ListAttributesAsync(id);
                var photos = await CatalogDataService.ListPhotosAsync(id);

                var model = new ProductDetailController()
                {
                    Product = product,
                    Attributes = attributes,
                    Photos = photos
                };

                return View(model);
            }
            catch (Exception ex)
            {
                return RedirectToAction("Index");
            }
        }
    }
}
