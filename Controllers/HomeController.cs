using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; 
using pos_billing_system.Models;

namespace pos_billing_system.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly Data.PosDbContext _context;
        private readonly IWebHostEnvironment _env;

        public HomeController(ILogger<HomeController> logger, Data.PosDbContext context, IWebHostEnvironment env)
        {
            _logger = logger;
            _context = context;
            _env = env;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> ResetDatabase()
        {
            try
            {
                var sqlPath = Path.Combine(_env.ContentRootPath, "sql", "drop_all_tables.sql");
                if (!System.IO.File.Exists(sqlPath)) 
                    return Content($"Error: SQL file not found at {sqlPath}");

                var sql = await System.IO.File.ReadAllTextAsync(sqlPath);
                await _context.Database.ExecuteSqlRawAsync(sql);
                
                // Re-initialize (Create tables + Seed data)
                Data.DbInitializer.Initialize(_context);

                return Content("Database Reset Successfully. All tables dropped and re-created with seed data. <a href='/'>Go Home</a>", "text/html");
            }
            catch (Exception ex)
            {
                return Content($"Error resetting DB: {ex.Message} <br> Stack: {ex.StackTrace}", "text/html");
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new Models.ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
