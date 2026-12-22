using ELabel.Data;
using ELabel.Extensions;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using Ganss.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace ELabel.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize()]
    public class IngredientController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<IngredientController> _logger;

        public IngredientController(ApplicationDbContext context, ILogger<IngredientController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Ingredient
        public IActionResult Index(string filterText = "", string sortOrder = "")
        {
            if (_context.Ingredient == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Ingredient'  is null.");
            }

            ViewBag.SortParmName = string.IsNullOrEmpty(sortOrder) ? "-Name" : "";
            ViewBag.SortParmCategory = sortOrder == "Category" ? "-Category" : "Category";
            ViewBag.SortParmENumber = sortOrder == "ENumber" ? "-ENumber" : "ENumber";
            ViewBag.SortParmAllergen = sortOrder == "Allergen" ? "-Allergen" : "Allergen";
            ViewBag.SortParmCustom = sortOrder == "Custom" ? "-Custom" : "Custom";

            IQueryable<Ingredient> query = _context.Ingredient.AsNoTracking();

            // Filter, in the database: every term is computed here so the query translates to SQL.

            if (!string.IsNullOrWhiteSpace(filterText))
            {
                filterText = filterText.Trim().ToLower();
                string nameText = filterText;
                ushort? filterENumber = ParseENumber(filterText);
                List<IngredientCategory> categories = FindCategoriesNamed(filterText);
                bool allergens = filterText == "allergen";
                bool custom = filterText == "custom";

                query = query.Where(t => t.Name.ToLower().Contains(nameText) ||
                                         categories.Contains(t.Category) ||
                                         filterENumber != null && t.ENumber == filterENumber ||
                                         allergens && t.Allergen ||
                                         custom && t.Custom);
            }

            // Sort

            switch (sortOrder)
            {
                default: // "Name":
                    query = query.OrderBy(t => t.Name).ThenBy(t => t.Id);
                    break;
                case "-Name":
                    query = query.OrderByDescending(t => t.Name).ThenByDescending(t => t.Id);
                    break;
                case "Category":
                    query = query.OrderBy(t => t.Category).ThenBy(t => t.Name).ThenBy(t => t.Id);
                    break;
                case "-Category":
                    query = query.OrderByDescending(t => t.Category).ThenByDescending(t => t.Name).ThenByDescending(t => t.Id);
                    break;
                case "ENumber":
                    query = query.OrderBy(t => t.ENumber).ThenBy(t => t.Name).ThenBy(t => t.Id);
                    break;
                case "-ENumber":
                    query = query.OrderByDescending(t => t.ENumber).ThenByDescending(t => t.Name).ThenByDescending(t => t.Id);
                    break;
                case "Allergen":
                    query = query.OrderBy(t => t.Allergen).ThenBy(t => t.Name).ThenBy(t => t.Id);
                    break;
                case "-Allergen":
                    query = query.OrderByDescending(t => t.Allergen).ThenByDescending(t => t.Name).ThenByDescending(t => t.Id);
                    break;
                case "Custom":
                    query = query.OrderBy(t => t.Custom).ThenBy(t => t.Name).ThenBy(t => t.Id);
                    break;
                case "-Custom":
                    query = query.OrderByDescending(t => t.Custom).ThenByDescending(t => t.Name).ThenByDescending(t => t.Id);
                    break;
            }

            ViewBag.FilterText = filterText;

            ViewBag.TopFiveCategories = _context.Ingredient.GroupBy(x => x.Category).Select(group => new { Category = group.Key, Count = group.Count() }).OrderByDescending(x => x.Count).Take(5).Select(g => g.Category).ToList();

            return View(query.ToList().Select(ingredient => ingredient.ToDto()).ToList());
        }

        // GET: Ingredient/Details/5
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null || _context.Ingredient == null)
            {
                return NotFound();
            }

            var ingredient = await _context.Ingredient
                .FirstOrDefaultAsync(m => m.Id == id);
            if (ingredient == null)
            {
                return NotFound();
            }

            IngredientDto ingredientDto = ingredient.ToDto();

            return View(ingredientDto);
        }

        // GET: Ingredient/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Ingredient/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Category,ENumber,Allergen")] IngredientDto ingredientDto)
        {
            ingredientDto.Id = Guid.NewGuid();

            ValidateCategoryIsOffered(ingredientDto.Category, current: null);
            await ValidateUniqueNameAsync(ingredientDto);

            if (ModelState.IsValid)
            {
                Ingredient ingredient = ingredientDto.ToIngredient();
                ingredient.Custom = true;

                _context.Add(ingredient);
                await _context.SaveChangesAsync();
                TempData.SetStatus($"Created '{ingredient.Name}'.");
                return RedirectToAction(nameof(Index));
            }
            return View(ingredientDto);
        }

        // GET: Ingredient/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null || _context.Ingredient == null)
            {
                return NotFound();
            }

            var ingredient = await _context.Ingredient.FindAsync(id);
            if (ingredient == null)
            {
                return NotFound();
            }

            if (!ingredient.Custom)
                return StandardIsReadOnly(ingredient.Id, ingredient.Name);

            IngredientDto ingredientDto = ingredient.ToDto();

            return View(ingredientDto);
        }

        // POST: Ingredient/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Name,Category,ENumber,Allergen,Custom,LocalizableStrings,Id")] IngredientDto ingredientDto)
        {
            if (id != ingredientDto.Id)
            {
                return NotFound();
            }

            var stored = await _context.Ingredient.Where(i => i.Id == id).Select(i => new { i.Category, i.Custom, i.Name }).FirstOrDefaultAsync();
            if (stored is { Custom: false })
                return StandardIsReadOnly(id, stored.Name);

            // The posted flag is ignored: only a custom ingredient gets this far.
            ingredientDto.Custom = true;
            ValidateCategoryIsOffered(ingredientDto.Category, stored?.Category);
            await ValidateUniqueNameAsync(ingredientDto);

            if (ModelState.IsValid)
            {
                try
                {
                    Ingredient ingredient = ingredientDto.ToIngredient();

                    _context.Update(ingredient);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!IngredientExists(ingredientDto.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData.SetStatus($"Saved '{ingredientDto.Name}'.");
                return RedirectToAction(nameof(Index));
            }
            return View(ingredientDto);
        }

        /// <summary>A standard ingredient keeps the name, category and translations the law gives it, so only custom ones are edited.</summary>
        private RedirectToActionResult StandardIsReadOnly(Guid id, string name)
        {
            _logger.LogWarning("Edit of the standard ingredient {IngredientId} was refused", id);
            TempData.SetStatus($"'{name}' is a standard ingredient: it follows the law and cannot be edited.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Ingredient/Delete/5
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null || _context.Ingredient == null)
            {
                return NotFound();
            }

            var ingredient = await _context.Ingredient
                .FirstOrDefaultAsync(m => m.Id == id);
            if (ingredient == null)
            {
                return NotFound();
            }

            ViewBag.UsedBy = await _context.FindProductsUsingIngredientAsync(ingredient.Id);
            return View(ingredient.ToDto());
        }

        // POST: Ingredient/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            if (_context.Ingredient == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Ingredient'  is null.");
            }
            var ingredient = await _context.Ingredient.FindAsync(id);
            if (ingredient == null)
            {
                return RedirectToAction(nameof(Index));
            }

            List<ProductTitle> usedBy = await _context.FindProductsUsingIngredientAsync(id);
            if (usedBy.Count > 0)
            {
                ModelState.AddModelError("CustomError", "This ingredient is still on the labels below. Remove it from those products first.");
                ViewBag.UsedBy = usedBy;
                return View(ingredient.ToDto());
            }

            _context.Ingredient.Remove(ingredient);
            await _context.SaveChangesAsync();
            TempData.SetStatus($"Deleted '{ingredient.Name}'.");
            return RedirectToAction(nameof(Index));
        }

        internal static List<IngredientCategory> FindCategoriesNamed(string filterText)
        {
            return Enum.GetValues<IngredientCategory>()
                       .Where(category => string.Equals(EnumHelper.GetDisplayName(category), filterText.Trim(), StringComparison.InvariantCultureIgnoreCase))
                       .ToList();
        }

        /// <summary>Reads "300", "E300" or "e 300" as the E number 300.</summary>
        internal static ushort? ParseENumber(string filterText)
        {
            string digits = filterText.Trim();
            if (digits.StartsWith('e') || digits.StartsWith('E'))
                digits = digits[1..].TrimStart();

            return ushort.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out ushort eNumber) ? eNumber : null;
        }

        private void ValidateCategoryIsOffered(IngredientCategory category, IngredientCategory? current)
        {
            if (!IngredientCategorySelectList.IsOffered(category, current))
            {
                ModelState.AddModelError(nameof(IngredientDto.Category), "The law no longer lists this category. Choose another one.");
            }
        }

        private async Task ValidateUniqueNameAsync(IngredientDto ingredientDto)
        {
            if (await _context.IsIngredientNameInUseAsync(ingredientDto.Name, ingredientDto.Category, ingredientDto.Id))
            {
                ModelState.AddModelError(nameof(IngredientDto.Name), $"There is already an ingredient '{ingredientDto.Name}' in this category.");
            }
        }

        private bool IngredientExists(Guid id)
        {
            return (_context.Ingredient?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        private Guid? FindIngredientId(string name, IngredientCategory category)
        {
            return _context.Ingredient.Where(e => e.Name == name && e.Category == category).AsNoTracking().FirstOrDefault()?.Id;
        }

        // GET: Ingredient/Export
        public async Task<IActionResult> Export()
        {
            var query = await _context.Ingredient
                                      .AsNoTracking()
                                      .OrderBy(i => i.Name)
                                      .ThenBy(i => i.Category)
                                      .ToListAsync();

            List<IngredientExcelDto> ingredients = query.Select(ingredient => ingredient.ToExcelDto()).ToList();

            byte[] byteArray;
            var excelMapper = new ExcelMapper();

            using (MemoryStream stream = new MemoryStream())
            {
                excelMapper.Save(stream, ingredients, "Ingredients");

                byteArray = stream.ToArray();
            }

            return File(byteArray, ContentTypes.Xlsx, "elabel-ingredients.xlsx");
        }

        // GET: Ingredient/Import
        public IActionResult Import()
        {
            return View();
        }

        // POST: Ingredient/Import
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import([Bind("File")] ImportFileUpload importFileUpload)
        {
            if (!ModelState.IsValid)
            {
                return View(importFileUpload);
            }

            if (importFileUpload.File == null || importFileUpload.File.Length == 0)
            {
                ModelState.AddModelError("CustomError", "Empty file!");
                return View(importFileUpload);
            }

            IEnumerable<IngredientExcelDto> importedIngredients;

            using (var memoryStream = new MemoryStream())
            {
                await importFileUpload.File.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                try
                {
                    ExcelMapper excelMapper = new ExcelMapper(memoryStream);
                    importedIngredients = excelMapper.Fetch<IngredientExcelDto>("Ingredients");
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "Ingredient import could not read {FileName}", importFileUpload.File.FileName);
                    ModelState.AddModelError("CustomError", "The file could not be read. Use an Excel file exported by E-Label, with an 'Ingredients' sheet.");
                    return View(importFileUpload);
                }
            }

            if (importedIngredients == null || !importedIngredients.Any())
            {
                ModelState.AddModelError("CustomError", "Empty excel!");
                return View(importFileUpload);
            }

            using (var transaction = _context.Database.BeginTransaction())
            {
                foreach (IngredientExcelDto importedIngredient in importedIngredients)
                {
                    Ingredient ingredient = importedIngredient.ToIngredient();

                    if (ingredient.Id == Guid.Empty)
                    {
                        Guid? existingId = FindIngredientId(ingredient.Name, ingredient.Category);

                        ingredient.Id = existingId == null ? Guid.NewGuid() : existingId.Value;
                    }

                    if (IngredientExists(ingredient.Id))
                    {
                        _context.Update(ingredient);
                    }
                    else
                    {
                        _context.Add(ingredient);
                    }

                    await _context.SaveChangesAsync();
                }

                // Commit transaction if all commands succeed, transaction will auto-rollback
                // when disposed if either commands fails
                transaction.Commit();
            }

            TempData.SetStatus($"Imported {importedIngredients.Count()} ingredients.");
            return RedirectToAction(nameof(Index));
        }
    }
}
