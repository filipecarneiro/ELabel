using ELabel.Data;
using ELabel.Labels;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELabel.Controllers
{
    [AllowAnonymous]
    public class LabelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly LabelReader _labelReader;

        public LabelController(ApplicationDbContext context, LabelReader labelReader)
        {
            _context = context;
            _labelReader = labelReader;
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

            LabelDto? labelDto = (await _labelReader.ReadAsync(id.Value, HttpContext.RequestAborted))?.Label;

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
    }
}
