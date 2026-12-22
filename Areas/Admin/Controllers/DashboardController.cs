using ELabel.Data;
using ELabel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace ELabel.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize()]
    public class DashboardController : Controller
    {
        private readonly DashboardReader _dashboardReader;

        public DashboardController(DashboardReader dashboardReader)
        {
            _dashboardReader = dashboardReader;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _dashboardReader.ReadAsync(DateOnly.FromDateTime(DateTime.UtcNow), HttpContext.RequestAborted));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
