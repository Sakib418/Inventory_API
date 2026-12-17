using InventoryAPI.Application.DTOs.Common;
using InventoryAPI.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using InventoryAPI.Domain.Entities;
using System.Security.AccessControl;
namespace InventoryAPI.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        private readonly IBrandService _brandService;
        private readonly ICustomerService _customerService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ISupplierService _supplierService;
        private readonly IProductService _productService;
        public ProductController(ICategoryService categoryService, IHttpContextAccessor httpContextAccessor, IBrandService brandService, ICustomerService customerService,
            ISupplierService supplierService, IProductService productService)
        {
            _categoryService = categoryService;
            _httpContextAccessor = httpContextAccessor;
            _brandService = brandService;
            _customerService = customerService;
            _supplierService = supplierService;
            _productService = productService;
           
        }
        // Get User ID from JWT or context
        private Guid GetCurrentUserId()
        {
            var userIdString = _httpContextAccessor.HttpContext?.User?.FindFirst("sub")?.Value
                               ?? _httpContextAccessor.HttpContext?.User?.Identity?.Name
                               ?? Guid.Empty.ToString();

            Guid.TryParse(userIdString, out var userId);
            return userId;
        }


        [HttpGet("categories")]
        public async Task<IActionResult> GetAllCategories()
        {
            var categories = await _categoryService.GetAllAsync();
            return Ok(categories);
        }

        /// <summary>One page of the category list; <c>search</c> matches the name.</summary>
        [HttpGet("categories/paged")]
        public async Task<IActionResult> GetCategoriesPaged([FromQuery] PageRequest request)
            => Ok(await _categoryService.GetPagedAsync(request));

        [HttpPost("categories")]
        public async Task<IActionResult> CreateCategory([FromBody] Category category)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //category.CreatedBy = userId;
            // Save and get new ID
            int id = await _categoryService.AddAsync(category);
            //return Ok(category);

            //Set the ID back to the object(optional, useful for returning full object)
            category.CategoryID = id;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = id },     // Route values
                category                        // Response body contains the created object
            );
        }
        [HttpGet("categories/{id}")]
        public async Task<IActionResult> GetCategory(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);
            if (category == null) return NotFound();
            return Ok(category);
        }

        //[HttpPatch("categories/{id}")]
        //public async Task<IActionResult> UpdateCategory(int id, [FromBody] Category category)
        //{
        //    if (id != category.CategoryID)
        //        return BadRequest("Category ID mismatch");
        //    var existingCategory = await _categoryService.GetByIdAsync(id);
        //    if (existingCategory == null)
        //        return NotFound();
        //    var userId = GetCurrentUserId();
        //    category.UpdatedBy = userId;
        //    await _categoryService.UpdateAsync(category);
        //    return NoContent();
        //}

        //[HttpDelete("categories/{id}")]
        //public async Task<IActionResult> DeleteCategory(int id)
        //{
        //    var existingCategory = await _categoryService.GetByIdAsync(id);
        //    if (existingCategory == null)
        //        return NotFound();
        //    await _categoryService.DeleteAsync(id);
        //    return NoContent();
        //}

        [HttpGet("brands")]
        public async Task<IActionResult> GetAllBrand()
        {
            var categories = await _brandService.GetAllAsync();
            return Ok(categories);
        }

        /// <summary>One page of the brand list; <c>search</c> matches the name.</summary>
        [HttpGet("brands/paged")]
        public async Task<IActionResult> GetBrandsPaged([FromQuery] PageRequest request)
            => Ok(await _brandService.GetPagedAsync(request));

        [HttpPost("brands")]

        public async Task<ActionResult> CreateBrand([FromBody] Brand brand)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //brand.CreatedBy = userId;
            // Save and get new ID
            int newBrandId = await _brandService.AddAsync(brand);


            //Set the ID back to the object(optional, useful for returning full object)
            brand.BrandID = newBrandId;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = newBrandId },     // Route values
                brand                        // Response body contains the created object
            );
        }

        [HttpGet("Customer")]
        public async Task<IActionResult> GetAllCustomer()
        {
            var categories = await _customerService.GetAllAsync();
            return Ok(categories);
        }

        /// <summary>One page of the customer list; <c>search</c> matches name, phone or email.</summary>
        [HttpGet("Customer/paged")]
        public async Task<IActionResult> GetCustomersPaged([FromQuery] PageRequest request)
            => Ok(await _customerService.GetPagedAsync(request));

        [HttpPost("Customer")]
        public async Task<ActionResult> CreateCustomer([FromBody] Customer customer)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //customer.CreatedBy = userId;
            // Save and get new ID
            int newCustomerId = await _customerService.AddAsync(customer);
            //Set the ID back to the object(optional, useful for returning full object)
            customer.CustomerID = newCustomerId;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = newCustomerId },     // Route values
                customer                        // Response body contains the created object
            );
        }


        [HttpPut("Customer")]
        public async Task<ActionResult> UpdateCustomer([FromBody] Customer customer)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //supplier.CreatedBy = userId;
            // Save and get new ID
            int newCustomerId = await _customerService.UpdateAsync(customer);
            //Set the ID back to the object(optional, useful for returning full object)
            customer.CustomerID = newCustomerId;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = newCustomerId },     // Route values
                customer                        // Response body contains the created object
            );
        }

        [HttpGet("suppliers")]
        public async Task<IActionResult> GetAllSupplier()
        {
            var suplliers = await _supplierService.GetAllAsync();
            return Ok(suplliers);
        }

        /// <summary>One page of the supplier list; <c>search</c> matches name, phone or email.</summary>
        [HttpGet("suppliers/paged")]
        public async Task<IActionResult> GetSuppliersPaged([FromQuery] PageRequest request)
            => Ok(await _supplierService.GetPagedAsync(request));

        [HttpPost("Supplier")]
        public async Task<ActionResult> CreateSupplier([FromBody] Supplier supplier)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //supplier.CreatedBy = userId;
            // Save and get new ID
            int newSupplierId = await _supplierService.AddAsync(supplier);
            //Set the ID back to the object(optional, useful for returning full object)
            supplier.SupplierID = newSupplierId;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = newSupplierId },     // Route values
                supplier                        // Response body contains the created object
            );
        }

        [HttpPut("Supplier")]
        public async Task<ActionResult> UpdateSupplier([FromBody] Supplier supplier)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //supplier.CreatedBy = userId;
            // Save and get new ID
            int newSupplierId = await _supplierService.UpdateAsync(supplier);
            //Set the ID back to the object(optional, useful for returning full object)
            supplier.SupplierID = newSupplierId;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = newSupplierId },     // Route values
                supplier                        // Response body contains the created object
            );
        }

        [HttpGet("products")]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _productService.GetAllAsync();
            return Ok(products);
        }

        /// <summary>
        /// One page of the product list; <c>search</c> matches description, product code,
        /// barcode, category name or brand name.
        /// </summary>
        [HttpGet("products/paged")]
        public async Task<IActionResult> GetProductsPaged([FromQuery] PageRequest request)
            => Ok(await _productService.GetPagedAsync(request));

        [HttpPost("products")]
        public async Task<IActionResult> CreateProduct([FromBody] Product product)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //product.crea = userId;
            // Save and get new ID
            int newProductId = await _productService.AddAsync(product);
            //return Ok(category);

            //Set the ID back to the object(optional, useful for returning full object)
            product.ProductID = newProductId;
            return CreatedAtAction(
                nameof(GetProduct),            // Action to fetch the resource
                new { id = newProductId },     // Route values
                product                        // Response body contains the created object
            );
        }

        [HttpGet("products/{id}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var category = await _productService.GetByIdAsync(id);
            if (category == null) return NotFound();
            return Ok(category);
        }

        [HttpPut("products")]
        public async Task<ActionResult> UpdateProduct([FromBody] Product product)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            //var userId = GetCurrentUserId();
            //supplier.CreatedBy = userId;
            // Save and get new ID
            int newProductId = await _productService.UpdateAsync(product);
            //Set the ID back to the object(optional, useful for returning full object)
            product.ProductID = newProductId;
            return CreatedAtAction(
                nameof(GetAllCategories),            // Action to fetch the resource
                new { id = newProductId },     // Route values
                product                        // Response body contains the created object
            );
        }
    }
}
