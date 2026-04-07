using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SV22T1020398.BusinessLayers;
using SV22T1020398.Models.Catalog;
using SV22T1020398.Models.Common;


namespace SV22T1020398.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.DataManager},{WebUserRoles.Administrator}")]
    /// <summary>
    /// Các chức năng liên quan đến mặt hàng
    /// </summary>
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH_INPUT = "ProductSearchInput";

        private async Task SetupViewBagsAsync()
        {
            var categoryInput = new PaginationSearchInput { Page = 1, PageSize = 999, SearchValue = "" };
            var categoryResult = await CatalogDataService.ListCategoriesAsync(categoryInput);
            ViewBag.Categories = categoryResult.DataItems;

            var supplierInput = new PaginationSearchInput { Page = 1, PageSize = 999, SearchValue = "" };
            var supplierResult = await PartnerDataService.ListSuppliersAsync(supplierInput);
            ViewBag.Suppliers = supplierResult.DataItems;
        }

        /// <summary>
        /// Giao diện tìm kiếm và hiển thị danh sách mặt hàng
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH_INPUT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            await SetupViewBagsAsync();
            return View(input);
        }

        /// <summary>
        /// Xử lý tìm kiếm mặt hàng (được gọi bằng AJAX)
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            ApplicationContext.SetSessionData(PRODUCT_SEARCH_INPUT, input);
            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            await SetupViewBagsAsync();

            var model = new Product()
            {
                ProductID = 0,
                IsSelling = true, // Mặc định tạo mới là đang bán
                Photo = "nophoto.png"
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);

            if (model == null)
                return RedirectToAction("Index");

            await SetupViewBagsAsync();
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.ProductID = id;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Save(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật thông tin mặt hàng";

                // Kiểm tra Validation
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

                if (data.CategoryID == 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

                if (data.SupplierID == 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                if (string.IsNullOrWhiteSpace(data.Unit))
                    ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");

                if (data.Price <= 0)
                    ModelState.AddModelError(nameof(data.Price), "Giá bán phải lớn hơn 0");

                if (!ModelState.IsValid)
                {
                    await SetupViewBagsAsync();
                    return View("Edit", data);
                }

                // Xử lý Upload file ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                // Xử lý dữ liệu rỗng trước khi nạp vào DB
                if (string.IsNullOrEmpty(data.ProductDescription)) data.ProductDescription = "";
                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";

                if (data.ProductID == 0)
                {
                    await CatalogDataService.AddProductAsync(data);
                }
                else
                {
                    await CatalogDataService.UpdateProductAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng kiểm tra dữ liệu hoặc thử lại sau");
                await SetupViewBagsAsync();
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            // Xử lý khi Submit form (POST)
            if (Request.Method == "POST")
            {
                var product = await CatalogDataService.GetProductAsync(id);

                // KHÔNG cho xóa nếu không tồn tại HOẶC đang hoạt động (IsSelling == true)
                if (product == null || product.IsSelling)
                {
                    return RedirectToAction("Index");
                }

                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            // Xử lý khi Load form (GET)
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
            {
                return RedirectToAction("Index");
            }

            // Giao diện chỉ cho phép xóa khi: mặt hàng KHÔNG hoạt động (!IsSelling) và KHÔNG phát sinh dữ liệu liên quan
            ViewBag.AllowDelete = !model.IsSelling && !await CatalogDataService.IsUsedProductAsync(id);

            return View(model);
        }

        public async Task<IActionResult> ListAttributes(int id)
        {
            var model = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.ProductID = id;
            return View(model);
        }

        public IActionResult CreateAttribute(int id)
        {
            ViewBag.Title = "Bổ sung thuộc tính cho sản phẩm";
            var model = new ProductAttribute()
            {
                ProductID = id,
                AttributeID = 0,
                DisplayOrder = 1
            };
            return View(model);
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật thông tin thuộc tính của sản phẩm";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
            {
                return RedirectToAction("Edit", new { id = id });
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            // Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");

            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị thuộc tính");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";
                // Trả về lại đúng View (Create hoặc Edit) kèm theo thông báo lỗi
                return View(data.AttributeID == 0 ? "CreateAttribute" : "EditAttribute", data);
            }

            // Lưu dữ liệu
            if (data.AttributeID == 0)
            {
                await CatalogDataService.AddAttributeAsync(data);
            }
            else
            {
                await CatalogDataService.UpdateAttributeAsync(data);
            }

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id = id });
        }

        public async Task<IActionResult> ListPhotos(int id)
        {
            // Lấy danh sách ảnh của mặt hàng
            var model = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.ProductID = id;
            return View(model);
        }

        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung hình ảnh cho sản phẩm";
            var model = new ProductPhoto()
            {
                ProductID = id,
                PhotoID = 0,
                IsHidden = false,
                DisplayOrder = 1 // Gợi ý giá trị mặc định
            };
            // Tái sử dụng lại view EditPhoto cho việc thêm mới
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật thông tin hình ảnh của sản phẩm";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
            {
                return RedirectToAction("Edit", new { id = id });
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            // Xử lý upload file ảnh
            if (uploadPhoto != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            // Nếu không có ảnh tải lên và cũng chưa có ảnh cũ thì set mặc định
            if (string.IsNullOrEmpty(data.Photo))
            {
                data.Photo = "nophoto.png";
            }
            if (string.IsNullOrEmpty(data.Description))
            {
                data.Description = "";
            }

            // Lưu dữ liệu vào DB
            if (data.PhotoID == 0)
            {
                await CatalogDataService.AddPhotoAsync(data);
            }
            else
            {
                await CatalogDataService.UpdatePhotoAsync(data);
            }

            // Quay lại trang Edit của sản phẩm (focus vào tab/phần photos)
            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeletePhotoAsync(photoId);
                return RedirectToAction("Edit", new { id = id });
            }

            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
            {
                return RedirectToAction("Edit", new { id = id });
            }

            return View(model);
        }
    }
}