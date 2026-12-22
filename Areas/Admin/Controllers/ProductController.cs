using ELabel.Data;
using ELabel.Extensions;
using ELabel.Labels;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using Ganss.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace ELabel.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize()]
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Producer _producer;
        private readonly ILogger<ProductController> _logger;
        private readonly IBaseUrlProvider _baseUrlProvider;

        public ProductController(ApplicationDbContext context, IOptions<Producer> producerConfiguration, ILogger<ProductController> logger, IBaseUrlProvider baseUrlProvider)
        {
            _context = context;
            _producer = producerConfiguration.Value;
            _logger = logger;
            _baseUrlProvider = baseUrlProvider;
        }

        // GET: Product
        public IActionResult Index(string filterText = "", string sortOrder = "")
        {
            if (_context.Product == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Product'  is null.");
            }

            ViewBag.SortParmName = sortOrder == "Name" ? "-Name" : "Name";
            ViewBag.SortParmVolume = sortOrder == "Volume" ? "-Volume" : "Volume";
            ViewBag.SortParmWineVintage = sortOrder == "WineVintage" ? "-WineVintage" : "WineVintage";
            ViewBag.SortParmWineCategory = sortOrder == "WineCategory" ? "-WineCategory" : "WineCategory";
            ViewBag.SortParmWineSugarContent = sortOrder == "WineSugarContent" ? "-WineSugarContent" : "WineSugarContent";
            ViewBag.SortParmWineAppelation = sortOrder == "WineAppelation" ? "-WineAppelation" : "WineAppelation";
            ViewBag.SortParmSku = sortOrder == "Sku" ? "-Sku" : "Sku";

            var query = _context.Product
                                .AsNoTracking()
                                .OrderByDescending(i => i.WineInformation.Vintage)
                                .ThenBy(i => i.Name)
                                .ThenBy(i => i.Volume)
                                .AsQueryable()
                                .AsEnumerable();

            // Filter

            if (!string.IsNullOrWhiteSpace(filterText))
            {
                filterText = filterText.Trim().ToLower();
                float filterFloat;
                ushort filterUShort;

                query = query.Where(p => p.Name.Contains(filterText, StringComparison.InvariantCultureIgnoreCase) ||
                                          p.Volume != null && float.TryParse(filterText, out filterFloat) && p.Volume == filterFloat ||
                                          p.WineInformation.Vintage != null && ushort.TryParse(filterText, out filterUShort) && p.WineInformation.Vintage == filterUShort ||
                                          p.WineInformation.Category != null && EnumHelper.GetDisplayName(p.WineInformation.Category)?.ToLower() == filterText ||
                                          p.WineInformation.SugarContent != null && EnumHelper.GetDisplayName(p.WineInformation.SugarContent)?.ToLower() == filterText ||
                                          p.WineInformation.Appellation != null && p.WineInformation.Appellation.Contains(filterText, StringComparison.InvariantCultureIgnoreCase) ||
                                          p.Logistics.Sku != null && p.Logistics.Sku.Contains(filterText, StringComparison.InvariantCultureIgnoreCase)

                                   );
            }

            // Sort

            switch (sortOrder)
            {
                default:
                    query = query.OrderByDescending(p => p.WineInformation.Vintage).ThenBy(p => p.Name).ThenBy(p => p.Volume);
                    break;
                case "Name":
                    query = query.OrderBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "-Name":
                    query = query.OrderByDescending(p => p.Name).ThenByDescending(p => p.Volume).ThenByDescending(p => p.WineInformation.Vintage);
                    break;
                case "Volume":
                    query = query.OrderBy(p => p.Volume).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "-Volume":
                    query = query.OrderByDescending(p => p.Volume).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "WineVintage":
                    query = query.OrderBy(p => p.WineInformation.Vintage).ThenBy(p => p.Name).ThenBy(p => p.Volume);
                    break;
                case "-WineVintage":
                    query = query.OrderByDescending(p => p.WineInformation.Vintage).ThenBy(p => p.Name).ThenBy(p => p.Volume);
                    break;
                case "WineCategory":
                    query = query.OrderBy(p => p.WineInformation.Category).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "-WineCategory":
                    query = query.OrderByDescending(p => p.WineInformation.Category).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "WineSugarContent":
                    query = query.OrderBy(p => p.WineInformation.SugarContent).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "-WineSugarContent":
                    query = query.OrderByDescending(p => p.WineInformation.SugarContent).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "WineAppelation":
                    query = query.OrderBy(p => p.WineInformation.Appellation).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "-WineAppelation":
                    query = query.OrderByDescending(p => p.WineInformation.Appellation).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "Sku":
                    query = query.OrderBy(p => p.Logistics.Sku).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
                case "-Sku":
                    query = query.OrderByDescending(p => p.Logistics.Sku).ThenBy(p => p.Name).ThenBy(p => p.Volume).ThenBy(p => p.WineInformation.Vintage);
                    break;
            }

            ViewBag.FilterText = filterText;

            ViewBag.UniqueWineVintages = _context.Product.AsNoTracking().Select(p => p.WineInformation.Vintage).Where(i => i.HasValue).Distinct().OrderByDescending(i => i).ToList();
            ViewBag.UniqueWineCategories = _context.Product.AsNoTracking().Select(p => p.WineInformation.Category).Where(i => i.HasValue).Distinct().OrderBy(i => i).ToList();
            ViewBag.UniqueWineSugarContents = _context.Product.AsNoTracking().Select(p => p.WineInformation.SugarContent).Where(i => i.HasValue).Distinct().OrderBy(i => i).ToList();
            ViewBag.UniqueWineAppellations = _context.Product.AsNoTracking().Select(p => p.WineInformation.Appellation).Where(i => !string.IsNullOrWhiteSpace(i)).Distinct().OrderBy(i => i).ToList();

            return View(query.ToList().Select(product => product.ToDetailsDto()).ToList());
        }

        // GET: Product/Details/5
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null || _context.Product == null)
            {
                return NotFound();
            }

            var product = await _context.Product
                                        .Include(p => p.Images.OrderBy(i => i.Width))
                                        .Include(p => p.ProductIngredients.OrderBy(pi => pi.Order))
                                        .ThenInclude(pi => pi.Ingredient)
                                        .AsSplitQuery()
                                        .AsNoTracking()
                                        .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            WineProductDetailsDto wineProductDetailsDto = product.ToDetailsDto();

            string baseUrl = _baseUrlProvider.GetBaseUrl();
            string labelUrl = product.GetAbsoluteLabelUrl(baseUrl, useRedirectUrl: true, useExternalShortUrl: true);
            string filename = "QR Code " + product.GetTitle();

            QrCodeInfo qrCodeInfo = new QrCodeInfo(labelUrl, filename);
            wineProductDetailsDto.QrCodeInfo = qrCodeInfo;

            ViewBag.ProducerName = _producer.Name;

            return View(wineProductDetailsDto);
        }

        // GET: Product/Preview/5
        [AllowAnonymous]
        public async Task<IActionResult> Preview(Guid? id)
        {
            if (id == null || _context.Product == null)
            {
                return NotFound();
            }

            var product = await _context.Product
                                        .AsNoTracking()
                                        .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            string? url = product.GetRelativeLabelUrl();

            if (string.IsNullOrWhiteSpace(url))
            {
                return NotFound();
            }

            return Redirect(url);
        }

        // GET: Product/Pdf/5?culture=pt
        public async Task<IActionResult> Pdf(Guid id, string? culture, [FromServices] LabelReader labelReader, [FromServices] LabelPdf labelPdf, [FromServices] IOptions<RequestLocalizationOptions> localization)
        {
            System.Globalization.CultureInfo? language = localization.Value.SupportedUICultures?.FirstOrDefault(c => c.Name == culture);

            if (language == null)
            {
                return BadRequest();
            }

            LabelRead? label = await labelReader.ReadAsync(id, HttpContext.RequestAborted);

            if (label == null)
            {
                return NotFound();
            }

            return File(labelPdf.Render(label, language), "application/pdf", LabelPdf.FileName(label.Label, language));
        }

        // GET: Product/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Product/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Volume,Weight,Kind,WineInformation")] WineProductCreateDto wineProductCreateDto)
        {
            if (ModelState.IsValid)
            {
                Product product = wineProductCreateDto.ToProduct();

                _context.Add(product);
                await _context.SaveChangesAsync();

                TempData.SetStatus($"Created '{product.Name}'. Fill in the rest of its label.");
                return RedirectToAction(nameof(Edit), new { id = product.Id });
            }
            return View(wineProductCreateDto);
        }

        // GET: Product/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null || _context.Product == null)
            {
                return NotFound();
            }

            var product = await _context.Product
                                        .Include(p => p.Images)
                                        .Include(p => p.ProductIngredients.OrderBy(pi => pi.Order))
                                        //.ThenInclude(pi => pi.Ingredient)
                                        .AsSplitQuery()
                                        .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            WineProductEditDto wineProductEditDto = product.ToEditDto();

            ViewBag.Ingredients = GetAvailableIngredientsList();
            ViewBag.ProducerName = _producer.Name;
            return View(wineProductEditDto);
        }

        // POST: Product/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name,Brand,Volume,Weight,Kind,WineInformation,ProductIngredients,PackagingGases,NutritionInformation,ResponsibleConsumption,Certifications,FoodBusinessOperator,PackagingOperator,Logistics,Portability,AdditionalInformation")] WineProductEditDto wineProductEditDto)
        {
            if (id != wineProductEditDto.Id)
            {
                return NotFound();
            }

            var product = await _context.Product.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            if (wineProductEditDto.Portability.ExternalShortUrl != null && !Uri.IsWellFormedUriString(wineProductEditDto.Portability.ExternalShortUrl, UriKind.Absolute))
            {
                ModelState.AddModelError("CustomError", "External short link is not an absolute url! Write a link with 'https://...'");
            }

            if (wineProductEditDto.Portability.RedirectUrl != null && !Uri.IsWellFormedUriString(wineProductEditDto.Portability.RedirectUrl, UriKind.Absolute))
            {
                ModelState.AddModelError("CustomError", "Redirect link is not an absolute url! Write a link with 'https://...'");
            }

            if (await _context.IsSkuInUseAsync(wineProductEditDto.Logistics.Sku, id))
            {
                ModelState.AddModelError("Logistics.Sku", $"SKU '{wineProductEditDto.Logistics.Sku}' is already used by another product. Each label needs its own SKU (for example, add the vintage: 0849-25).");
            }

            if (FindRepeatedIngredientIds(wineProductEditDto.ProductIngredients).Count > 0)
            {
                ModelState.AddModelError("CustomError", "Duplicated ingredient! Please remove the repeated ingredient from the list.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    wineProductEditDto.ApplyTo(product);
                    _context.Update(product);

                    await StageProductIngredientsAsync(product.Id, wineProductEditDto.ProductIngredients);

                    // One save, so a failure leaves neither the product nor its ingredients half updated.
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData.SetStatus($"Saved '{product.Name}'.");
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Ingredients = GetAvailableIngredientsList();
            return View(wineProductEditDto);
        }

        // POST: Product/Duplicate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duplicate(Guid? id)
        {
            if (id == null || _context.Product == null)
            {
                return NotFound();
            }

            var product = await _context.Product
                                        .Include(p => p.Images)
                                        .Include(p => p.ProductIngredients.OrderBy(pi => pi.Order))
                                        //.ThenInclude(pi => pi.Ingredient)
                                        .AsSplitQuery()
                                        .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            Product newProduct = product.DeepCopy();
            newProduct.Name = "Copy of " + product.Name;
            newProduct.Logistics.Sku = null;
            //newProduct.Logistics.Ean = null;
            newProduct.Portability.ExternalShortUrl = null;

            _context.Add(newProduct);
            await _context.SaveChangesAsync();

            TempData.SetStatus($"Duplicated '{product.Name}'. Give the copy its own SKU.");
            return RedirectToAction(nameof(Edit), new { id = newProduct.Id });
        }

        // GET: Product/Delete/5
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null || _context.Product == null)
            {
                return NotFound();
            }

            var product = await _context.Product
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product.ToDetailsDto());
        }

        // POST: Product/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            if (_context.Product == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Product'  is null.");
            }

            var product = await _context.Product.FindAsync(id);
            if (product != null)
            {
                _context.Product.Remove(product);
                TempData.SetStatus($"Deleted '{product.Name}'.");
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(Guid id)
        {
            return (_context.Product?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        private Guid? FindProductId(string name, float? volume, ushort? wineVintage)
        {
            return _context.Product.Where(e => e.Name == name && e.Volume == volume && e.WineInformation.Vintage == wineVintage).AsNoTracking().FirstOrDefault()?.Id;
        }

        private async Task StageProductIngredientsAsync(Guid productId, IEnumerable<ProductIngredientDto> productIngredientDtos)
        {
            List<ProductIngredient> productIngredients = await _context.ProductIngredient
                                                                      .Where(pi => pi.ProductId == productId)
                                                                      .ToListAsync();

            // Rows the form no longer lists are removed; the loop revives the ones it keeps.
            productIngredients.ForEach(pi => _context.Entry(pi).State = EntityState.Deleted);

            short order = 0;
            foreach (ProductIngredientDto productIngredientDto in productIngredientDtos.OrderBy(pi => pi.Order))
            {
                ProductIngredient? productIngredient = productIngredients.FirstOrDefault(pi => pi.Id == productIngredientDto.Id);

                if (productIngredientDto.ToDelete)
                    continue;

                if (productIngredient == null)
                {
                    _context.Add(new ProductIngredient()
                    {
                        Id = Guid.NewGuid(),
                        ProductId = productId,
                        IngredientId = productIngredientDto.IngredientId,
                        Order = ++order
                    });
                }
                else
                {
                    productIngredient.IngredientId = productIngredientDto.IngredientId;
                    productIngredient.Order = ++order;
                    _context.Entry(productIngredient).State = EntityState.Modified;
                }
            }
        }

        private const int MaxImportErrorsShown = 10;

        /// <summary>Lists each error of the file on its own, under a lead that says nothing was imported.</summary>
        private ViewResult RejectImport(ImportFileUpload importFileUpload, IReadOnlyList<string> errors)
        {
            _logger.LogInformation("Product import rejected with {ErrorCount} errors", errors.Count);

            foreach (string error in errors.Take(MaxImportErrorsShown))
                ModelState.AddModelError("CustomError", error);

            if (errors.Count > MaxImportErrorsShown)
                ModelState.AddModelError("CustomError", $"And {errors.Count - MaxImportErrorsShown} more.");

            ViewData["FormErrorsLead"] = "Nothing was imported. Fix these rows and upload the file again.";
            return View(importFileUpload);
        }

        /// <summary>
        /// The export carries only the 1x image, so regenerating from an unchanged one would drop the larger sizes.
        /// </summary>
        internal static bool ShouldReplaceImages([NotNullWhen(true)] byte[]? importedImage, byte[]? exportedImage)
        {
            if (importedImage == null)
                return false;

            return exportedImage == null || !importedImage.AsSpan().SequenceEqual(exportedImage);
        }

        internal static List<Guid> FindRepeatedIngredientIds(IEnumerable<ProductIngredientDto> productIngredients)
        {
            return productIngredients.Where(pi => !pi.ToDelete)
                                     .GroupBy(pi => pi.IngredientId)
                                     .Where(group => group.Count() > 1)
                                     .Select(group => group.Key)
                                     .ToList();
        }

        internal static List<string> FindRepeatedSkus(IEnumerable<ProductExcelDto> products)
        {
            return products.Select(p => p.Logistics?.Sku)
                           .Where(sku => !string.IsNullOrWhiteSpace(sku))
                           .GroupBy(sku => sku!)
                           .Where(group => group.Count() > 1)
                           .Select(group => group.Key)
                           .ToList();
        }

        /// <summary>
        /// Applies the rules of the product form to each row, which ExcelMapper does not; rows are numbered as Excel shows them.
        /// </summary>
        internal static List<string> ValidateImportedProducts(IEnumerable<ProductExcelDto> products)
        {
            RangeAttribute volumeRange = new(typeof(float), Product.MinVolume, Product.MaxVolume)
            {
                ParseLimitsInInvariantCulture = true,
                ConvertValueInInvariantCulture = true,
                ErrorMessage = Product.VolumeRangeMessage
            };

            List<string> errors = [];
            int row = 1;
            foreach (ProductExcelDto product in products)
            {
                row++;
                List<ValidationResult> results = [];

                if (string.IsNullOrWhiteSpace(product.Name))
                    results.Add(new ValidationResult("The name is required."));
                else if (product.Name.Length > 100)
                    results.Add(new ValidationResult("The name has more than 100 characters."));

                if (product.Brand?.Length > 100)
                    results.Add(new ValidationResult("The brand has more than 100 characters."));

                if (product.Volume is null)
                    results.Add(new ValidationResult(Product.VolumeRequiredMessage));
                else if (!volumeRange.IsValid(product.Volume))
                    results.Add(new ValidationResult(Product.VolumeRangeMessage));

                foreach (object part in new object?[] { product.WineInformation, product.NutritionInformation, product.NutritionInformation?.Energy, product.Logistics, product.FoodBusinessOperator, product.PackagingOperator, product.Portability }.OfType<object>())
                    Validator.TryValidateObject(part, new ValidationContext(part), results, validateAllProperties: true);

                errors.AddRange(results.Select(result => $"Row {row} ('{product.Name}'): {result.ErrorMessage}"));
            }

            return errors;
        }

        /// <summary>
        /// Reads the Type column of a file exported before category and colour were split, for the rows that have no category;
        /// rows are numbered as Excel shows them.
        /// </summary>
        internal static List<string> ApplyLegacyWineTypes(IReadOnlyList<ProductExcelDto> products, IReadOnlyList<IDictionary<string, object?>> rows)
        {
            List<string> errors = [];
            for (int index = 0; index < products.Count && index < rows.Count; index++)
            {
                WineInformation wine = products[index].WineInformation;
                if (wine.Category is not null || !rows[index].TryGetValue("Type", out object? cell) || cell is null || string.IsNullOrWhiteSpace(cell.ToString()))
                    continue;

                string text = Convert.ToString(cell, CultureInfo.InvariantCulture)!.Trim();
                if (!Enum.TryParse(text, ignoreCase: true, out WineType type) || !Enum.IsDefined(type))
                {
                    errors.Add($"Row {index + 2} ('{products[index].Name}'): the type '{text}' is not one of {string.Join(", ", Enum.GetNames<WineType>())}.");
                    continue;
                }

                wine.Category = type.Category();
                wine.Colour ??= type.Colour();
            }

            return errors;
        }

        internal static List<string> FindUnknownIngredients(IEnumerable<ProductExcelDto> products, IReadOnlySet<Guid> knownIngredientIds)
        {
            return products.SelectMany(p => (p.IngredientIdList ?? [])
                                .Where(id => !knownIngredientIds.Contains(id))
                                .Select(id => $"{id} (in '{p.Name}')"))
                           .Distinct()
                           .ToList();
        }

        private async Task<HashSet<Guid>> FindExistingIngredientIdsAsync(IEnumerable<ProductExcelDto> products)
        {
            List<Guid> referencedIds = products.SelectMany(p => p.IngredientIdList ?? []).Distinct().ToList();

            return (await _context.Ingredient.Where(i => referencedIds.Contains(i.Id)).Select(i => i.Id).ToListAsync()).ToHashSet();
        }

        private SelectList GetAvailableIngredientsList()
        {
            var ingredients = _context.Ingredient
                                .AsNoTracking()
                                .Select(i => new
                                {
                                    i.Id,
                                    Name = i.Name + " (" + EnumHelper.GetDisplayName(i.Category) + ")"
                                })
                                .ToList();

            return new SelectList(ingredients, "Id", "Name");
        }

        private bool ImageExists(Guid id)
        {
            return (_context.Image?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        // GET: Product/Export
        public async Task<IActionResult> Export()
        {
            var query = await _context.Product
                                      .Include(p => p.Images.Where(i => i.PixelDensity == Image.ExportPixelDensity))
                                      .Include(p => p.ProductIngredients.OrderBy(pi => pi.Order))
                                      //.ThenInclude(pi => pi.Ingredient)
                                      .AsSplitQuery()
                                      .AsNoTracking()
                                      .OrderBy(p => p.Name)
                                      .ToListAsync();

            List<ProductExcelDto> products = query.Select(product => product.ToExcelDto()).ToList();

            string baseUrl = _baseUrlProvider.GetBaseUrl();
            foreach (ProductExcelDto product in products)
            {
                if (product.Code is not null)
                    product.LabelUrl = Product.GetAbsoluteLabelUrl(baseUrl, product.Code);
            }

            byte[] byteArray;
            var excel = new ExcelMapper();

            using (MemoryStream stream = new MemoryStream())
            {
                excel.Save(stream, products, "Products");

                byteArray = stream.ToArray();
            }

            return File(byteArray, ContentTypes.Xlsx, "elabel-products.xlsx");
        }

        // GET: Product/Import
        public IActionResult Import()
        {
            return View();
        }

        // POST: Product/Import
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

            IEnumerable<ProductExcelDto> importedProducts;
            List<string> legacyTypeErrors;

            using (var memoryStream = new MemoryStream())
            {
                await importFileUpload.File.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                try
                {
                    ExcelMapper excelMapper = new ExcelMapper(memoryStream);
                    List<ProductExcelDto> products = excelMapper.Fetch<ProductExcelDto>("Products").ToList();
                    legacyTypeErrors = ApplyLegacyWineTypes(products, excelMapper.Fetch("Products").Cast<IDictionary<string, object?>>().ToList());
                    importedProducts = products;
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "Product import could not read {FileName}", importFileUpload.File.FileName);
                    ModelState.AddModelError("CustomError", "The file could not be read. Use an Excel file exported by E-Label, with a 'Products' sheet.");
                    return View(importFileUpload);
                }
            }

            if (importedProducts == null || !importedProducts.Any())
            {
                ModelState.AddModelError("CustomError", "Empty excel!");
                return View(importFileUpload);
            }

            if (legacyTypeErrors.Count > 0)
            {
                return RejectImport(importFileUpload, legacyTypeErrors);
            }

            List<string> repeatedSkus = FindRepeatedSkus(importedProducts);
            if (repeatedSkus.Count > 0)
            {
                ModelState.AddModelError("CustomError", $"The file repeats the SKU {string.Join(", ", repeatedSkus)}. Each product needs its own SKU; nothing was imported.");
                return View(importFileUpload);
            }

            List<string> invalidRows = ValidateImportedProducts(importedProducts);
            if (invalidRows.Count > 0)
            {
                return RejectImport(importFileUpload, invalidRows);
            }

            List<string> unknownIngredients = FindUnknownIngredients(importedProducts, await FindExistingIngredientIdsAsync(importedProducts));
            if (unknownIngredients.Count > 0)
            {
                ModelState.AddModelError("CustomError", $"The file refers to ingredients that do not exist: {string.Join(", ", unknownIngredients)}. Import the ingredients first; nothing was imported.");
                return View(importFileUpload);
            }

            using (var transaction = _context.Database.BeginTransaction())
            {
                foreach (ProductExcelDto importedProduct in importedProducts)
                {
                    Product product = importedProduct.ToProduct();
                    product.Images.Clear();
                    product.ProductIngredients.Clear();

                    if (product.Id == Guid.Empty)
                    {
                        Guid? existingId = FindProductId(product.Name, product.Volume, product.WineInformation.Vintage);

                        product.Id = existingId == null ? Guid.NewGuid() : existingId.Value;
                    }

                    if (await _context.IsSkuInUseAsync(product.Logistics.Sku, product.Id))
                    {
                        ModelState.AddModelError("CustomError", $"SKU '{product.Logistics.Sku}' of '{product.Name}' is already used by another product; nothing was imported.");
                        return View(importFileUpload);
                    }

                    if (ProductExists(product.Id))
                    {
                        _context.Update(product);
                    }
                    else
                    {
                        _context.Add(product);
                    }

                    await _context.SaveChangesAsync();

                    if (importedProduct.IngredientIdList != null)
                    {
                        // Delete existing Product Ingredients

                        await _context.ProductIngredient.Where(i => i.ProductId == product.Id).ExecuteDeleteAsync();

                        // Add Product Ingredients to database

                        short order = 0;
                        foreach (Guid ingredientId in importedProduct.IngredientIdList)
                        {
                            ProductIngredient productIngredient = new ProductIngredient()
                            {
                                Id = Guid.NewGuid(),
                                ProductId = product.Id,
                                IngredientId = ingredientId,
                                Order = ++order
                            };

                            _context.Add(productIngredient);
                        }

                        await _context.SaveChangesAsync();
                    }

                    if (importedProduct.ImageDataUrl != null && !string.IsNullOrEmpty(importedProduct.ImageDataUrl))
                    {
                        byte[]? imageByteBuffer = ImageHelper.ConvertFromDataUrl(importedProduct.ImageDataUrl);

                        byte[]? exportedImage = await _context.Image
                                                              .Where(i => i.ProductId == product.Id && i.PixelDensity == Image.ExportPixelDensity)
                                                              .Select(i => i.Content)
                                                              .FirstOrDefaultAsync();

                        if (!ShouldReplaceImages(imageByteBuffer, exportedImage))
                            continue;

                        int? biggerSideLenght = ImageHelper.GetBiggerSideLenght(imageByteBuffer);

                        if (biggerSideLenght == null || biggerSideLenght < Image.MinBiggerSideLenght)
                        {
                            _logger.LogWarning("Imported image of product {ProductId} skipped: bigger side {BiggerSide} px, minimum {MinimumSide} px", product.Id, biggerSideLenght, Image.MinBiggerSideLenght);
                            continue;
                        }

                        OptimizedImage?[] optimizedImages = ImageHelper.OptimizedSet(imageByteBuffer, Image.DefaultSizes, Image.DefaultQuality);

                        if (optimizedImages == null)
                        {
                            _logger.LogWarning("Imported image of product {ProductId} skipped: it could not be resized", product.Id);
                            continue;
                        }

                        // Delete existing images

                        await _context.Image.Where(i => i.ProductId == product.Id).ExecuteDeleteAsync();

                        // Add images to database

                        foreach (OptimizedImage? optimizedImage in optimizedImages)
                        {
                            if (optimizedImage == null)
                                continue;

                            Image image = new Image()
                            {
                                Id = Guid.NewGuid(),
                                ProductId = product.Id,
                                Content = optimizedImage.Content,
                                ContentType = optimizedImage.ContentType,
                                Width = optimizedImage.Width,
                                Height = optimizedImage.Height,
                                PixelDensity = optimizedImage.PixelDensity
                            };

                            _context.Add(image);
                        }

                        await _context.SaveChangesAsync();
                    }
                }

                // Commit transaction if all commands succeed, transaction will auto-rollback
                // when disposed if either commands fails
                transaction.Commit();
            }

            TempData.SetStatus($"Imported {importedProducts.Count()} products.");
            return RedirectToAction(nameof(Index));
        }

        // POST: Product/DeleteImage/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(Guid id)
        {
            if (_context.Image == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Image'  is null.");
            }

            await _context.Image.Where(i => i.ProductId == id).ExecuteDeleteAsync();

            TempData.SetStatus("Deleted the image.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Product/ChangeImage
        public IActionResult ChangeImage(Guid id)
        {
            ImageFileUpload imageFileUpload = new ImageFileUpload()
            {
                ProductId = id
            };

            ViewData["ProductTitle"] = _context.Product.Find(id)?.GetTitle();
            return View(imageFileUpload);
        }

        // POST: Analysis/ChangeImage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeImage(Guid id, [Bind("File,ProductId")] ImageFileUpload imageFileUpload)
        {
            if (id != imageFileUpload.ProductId)
            {
                return NotFound();
            }

            string? ProductTitle = _context.Product.Find(id)?.GetTitle();

            if (!ModelState.IsValid)
            {
                ViewData["ProductTitle"] = ProductTitle;
                return View(imageFileUpload);
            }

            if (imageFileUpload.File == null || imageFileUpload.File.Length == 0)
            {
                ModelState.AddModelError("CustomError", "Empty file!");
                ViewData["ProductTitle"] = ProductTitle;
                return View(imageFileUpload);
            }

            byte[] byteArray;

            using (MemoryStream memoryStream = new MemoryStream())
            {
                await imageFileUpload.File.CopyToAsync(memoryStream);

                memoryStream.Position = 0;
                byteArray = memoryStream.ToArray();
            }

            try
            {
                // Test image

                int? biggerSideLenght = ImageHelper.GetBiggerSideLenght(byteArray);

                if (biggerSideLenght == null)
                {
                    ModelState.AddModelError("CustomError", $"Invalid image format! Try another file.");
                    ViewData["ProductTitle"] = ProductTitle;
                    return View(imageFileUpload);
                }

                if (biggerSideLenght < Image.MinBiggerSideLenght)
                {
                    ModelState.AddModelError("CustomError", $"Image is too small (The bigger side has {biggerSideLenght}px)! Choose an image with, at least, {Image.MinBiggerSideLenght} pixels in width or height.");
                    ViewData["ProductTitle"] = ProductTitle;
                    return View(imageFileUpload);
                }

                OptimizedImage?[] optimizedImages;
                try
                {
                    optimizedImages = ImageHelper.OptimizedSet(byteArray, Image.DefaultSizes, Image.DefaultQuality);
                }
                catch (Exception e)
                {
                    // A file whose header looks like an image but cannot be decoded is bad input, not a fault of the app.
                    _logger.LogWarning(e, "Image {FileName} for product {ProductId} could not be decoded", imageFileUpload.File.FileName, id);
                    ModelState.AddModelError("CustomError", "The image could not be processed. Try another JPEG, PNG or WebP file.");
                    ViewData["ProductTitle"] = ProductTitle;
                    return View(imageFileUpload);
                }

                // Delete existing images

                await _context.Image.Where(i => i.ProductId == id).ExecuteDeleteAsync();

                // Add images to database

                foreach (OptimizedImage? optimizedImage in optimizedImages)
                {
                    if (optimizedImage == null)
                        continue;

                    Image image = new Image()
                    {
                        Id = Guid.NewGuid(),
                        ProductId = id,
                        Content = optimizedImage.Content,
                        ContentType = optimizedImage.ContentType,
                        Width = optimizedImage.Width,
                        Height = optimizedImage.Height,
                        PixelDensity = optimizedImage.PixelDensity
                    };

                    _context.Add(image);
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Image upload failed for product {ProductId} with file {FileName}", id, imageFileUpload.File.FileName);
                ModelState.AddModelError("CustomError", "The image could not be processed. Try another JPEG, PNG or WebP file.");
                ViewData["ProductTitle"] = ProductTitle;
                return View(imageFileUpload);
            }

            TempData.SetStatus("Changed the image.");
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddIngredient([Bind("ProductIngredients")] WineProductEditDto wineProductEditDto)
        {
            wineProductEditDto.ProductIngredients.Add(new ProductIngredientDto()
            {
                Id = Guid.Empty,
                ProductId = wineProductEditDto.Id,
                IngredientId = Guid.Empty,
                Order = (short)(wineProductEditDto.ProductIngredients.Count() + 1)
            });

            ViewBag.Ingredients = GetAvailableIngredientsList();
            return PartialView("ProductIngredients", wineProductEditDto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveIngredient([Bind("ProductIngredients")] WineProductEditDto wineProductEditDto)
        {
            if (wineProductEditDto.ProductIngredients.Count == 0)
            {
                ViewBag.Ingredients = GetAvailableIngredientsList();
                return PartialView("ProductIngredients", wineProductEditDto);
            }

            wineProductEditDto.ProductIngredients.RemoveAt(wineProductEditDto.ProductIngredients.Count - 1);

            ViewBag.Ingredients = GetAvailableIngredientsList();
            return PartialView("ProductIngredients", wineProductEditDto);
        }

    }
}
