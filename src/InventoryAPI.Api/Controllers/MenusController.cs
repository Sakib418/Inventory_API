using InventoryAPI.Application.DTOs.Menu;
using InventoryAPI.Application.Interfaces;
using InventoryAPI.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MenusController : ControllerBase
    {
        private readonly IMenuService _menuService;
        private readonly UserManager<ApplicationUser> _userManager;
        public MenusController(IMenuService menuService, UserManager<ApplicationUser> userManager)
        {
            _menuService = menuService;
            _userManager = userManager;
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [HttpGet("get-user-menus")]
        public async Task<IActionResult> GetMenusForUser()
        {
            try
            {
                var userId = _userManager.GetUserId(User);
                var menus = await _menuService.GetMenusForUserAsync(userId!);
                return Ok(menus);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw;
            }
        }

        [HttpGet("get-menus")]
        public async Task<IActionResult> GetMenus()
        {
            try
            {
                var menus = await _menuService.GetMenus();
                return Ok(menus);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw;
            }
        }

        [HttpGet("get-role-menus/{roleId}")]
        public async Task<ActionResult> GetRoleWiseMenus(string roleId)
        {
            var roleWiseMenus = await _menuService.GetRoleWiseMenus(roleId);
            return Ok(roleWiseMenus);
        }

        [HttpPost("assign-menus-to-role")]
        public async Task<ActionResult> AssignMenuToRole([FromBody] AssignMenusRequest request)
        {
            bool result = await _menuService.AssignMenuToRole(request.RoleId, request.MenuIds);
            if (!result)
                return BadRequest(new { Message = "Failed to assign menus to role" });
            return Ok(new { Message = "Menus assigned to role successfully" });
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboardData()
        {
            var dashboardData = _menuService.GetDashboardData();
            return Ok(dashboardData.Result);
        }


    }
}
