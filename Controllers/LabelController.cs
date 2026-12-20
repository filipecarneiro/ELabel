using ELabel.Data;
using ELabel.Extensions;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ELabel.Controllers
{
    [AllowAnonymous]
    public class LabelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Producer _producer;
        private readonly IBaseUrlProvider _baseUrlProvider;

        public LabelController(ApplicationDbContext context, IOptions<Producer> producerConfiguration, IBaseUrlProvider baseUrlProvider)
        {
            _context = context;
            _producer = producerConfiguration.Value;
            _baseUrlProvider = baseUrlProvider;
        }

        // GET: l/code
        [Route("l/{code?}")]
        public async Task<IActionResult> Page(string code)
        {
            if (code == null || _context.Product == null)
            {
                return NotFound();
            }

            Guid? id = await _context.FindLabelProductIdAsync(code, HttpContext.RequestAborted);

            if (id == null)
            {
                return NotFound();
            }

            LabelDto? labelDto = await GetLabelAsync(id.Value);

            if (labelDto == null)
            {
                return NotFound();
            }

            if (labelDto.Portability != null && !string.IsNullOrWhiteSpace(labelDto.Portability.RedirectUrl))
            {
                return Redirect(labelDto.Portability.RedirectUrl);
            }

            return View(labelDto);
        }

        private async Task<LabelDto?> GetLabelAsync(Guid id)
        {
            var product = await _context.Product
                            .Include(p => p.Images.OrderBy(i => i.Width))
                            .Include(p => p.ProductIngredients.OrderBy(pi => pi.Order))
                            .ThenInclude(pi => pi.Ingredient)
                            .AsSplitQuery()
                            .AsNoTracking()
                            .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null)
            {
                return null;
            }

            LabelDto labelDto = product.ToLabelDto();

            if (labelDto.FoodBusinessOperator != null && String.IsNullOrWhiteSpace(labelDto.FoodBusinessOperator.Name))
            {
                labelDto.FoodBusinessOperator.Name = _producer.Name;
            }

            string baseUrl = _baseUrlProvider.GetBaseUrl();
            labelDto.LabelUrl = product.GetAbsoluteLabelUrl(baseUrl, false, false);
            labelDto.ShareImageUrl = baseUrl + "/img/icon.png";

            return labelDto;
        }

    }
}
