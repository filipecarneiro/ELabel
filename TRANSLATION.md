# Translation guide

The label is shown in the 24 official languages of the European Union. Its translations live in the code, in two places:

- **Base terms**, such as the ingredient categories, are in the glossary [Resources/Glossary/glossary.json](Resources/Glossary/glossary.json). Each term lists, per language, its grammatical forms (singular and plural, and later case and gender) and names the `official` one, copied from the source act.
- **Whole sentences**, such as headings and warnings, are in [Resources/SharedResource.resx](Resources/SharedResource.resx) for English and `Resources/SharedResource.<language>.resx` for the others. A sentence is translated whole; it never composes a glossary term.

## Terms defined by EU law

Wherever EU law defines a term, its translation must be the wording of the official text in that language, taken from [EUR-Lex](https://eur-lex.europa.eu/), where every language version is equally authentic. This applies, for example, to:

- the ingredient categories, from Annex VII Part C of [Regulation (EU) No 1169/2011](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02011R1169-20250401) and, for wine, Annex I Part A Table 2 of [Delegated Regulation (EU) 2019/934](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0934-20241229);
- the wine particulars of [Delegated Regulation (EU) 2019/33](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0033-20250118), such as "Bottled in a protective atmosphere".

The law gives one form of each term, and not always the same number in every language: the Italian text of Regulation 1169/2011 uses the plural where the English uses the singular. The label shows the official form; the other forms are translations that await review by native speakers, and the test output lists them per language.

## How the label writes the terms

A term the label writes inside a sentence, such as a category, an ingredient or a nutrient in a list, is kept as running text: it loses the capital that starts its table cell or title, except in German, where nouns keep it, and where it starts with a place name ("Aleppo pine resin"). The label capitalises only the first letter of the list. A producer who also bottles is introduced by both indications of Article 46 of Delegated Regulation 2019/33, grouped as its paragraph 5 allows, with a last word they share written once ("produced and bottled by"); in Greek and Croatian, whose two indications differ in grammar, the group is reworded, a translation awaiting review by native speakers. Where the act follows a name with an alternative in parentheses (Polish "wartość energetyczna (energia)"), the label keeps the first wording. When nutrients are negligible and the producer sets `Producer__NegligibleNutrients` to `Statement`, the label writes the sentence of Article 34(5) of Regulation 1169/2011 as the act words it, with the nutrients in its gap and in the case the gap governs ("Sudėtyje yra labai mažas riebalų, druskos kiekis"); those declined forms are translations awaiting review by native speakers.

An ingredient whose name the law defines, such as an allergen of Annex I Part A of Delegated Regulation 2019/33, an oenological substance of Table 2 of Delegated Regulation 2019/934, a raw material of Article 48a of Delegated Regulation 2019/33, or sucrose, shows the glossary's official name, ahead of the translations stored with the ingredient; every other ingredient keeps its stored translations.

## Sources

The tests check, in every language, each group of terms against the official text kept in [tests/ELabel.Tests/Data](tests/ELabel.Tests/Data), so a translation that drifts from the law fails the build:

| Terms | Source | Kept in |
|---|---|---|
| Heading of the list of ingredients | Article 18(1) of Regulation 1169/2011 | [official-ingredients-heading.json](tests/ELabel.Tests/Data/official-ingredients-heading.json) |
| Ingredient categories | Annex VII Part C of Regulation 1169/2011 | [official-ingredient-categories.json](tests/ELabel.Tests/Data/official-ingredient-categories.json) |
| Heading and 'per 100 ml' caption of the nutrition table | Chapter IV Section 3 and Article 32 of Regulation 1169/2011 | [official-nutrition-heading.json](tests/ELabel.Tests/Data/official-nutrition-heading.json) |
| 'Per portion' column of the nutrition table, beside 'per 100 ml' when the portion is not 100 ml | Article 33 of Regulation 1169/2011 | [official-nutrition-portion.json](tests/ELabel.Tests/Data/official-nutrition-portion.json) |
| Statement replacing negligible nutrients beside the nutrition table | Article 34(5) of Regulation 1169/2011 | [official-negligible-amounts.json](tests/ELabel.Tests/Data/official-negligible-amounts.json) |
| Rows of the nutrition table | Annex XV of Regulation 1169/2011 | [official-nutrition-declaration.json](tests/ELabel.Tests/Data/official-nutrition-declaration.json) |
| Sugar content | Annex III of Delegated Regulation 2019/33 | [official-sugar-content.json](tests/ELabel.Tests/Data/official-sugar-content.json) |
| Allergens | Annex I Part A of Delegated Regulation 2019/33 | [official-allergen-terms.json](tests/ELabel.Tests/Data/official-allergen-terms.json) |
| Bottler, packager, producer, vendor and importer indications | Article 46 of Delegated Regulation 2019/33 | [official-operators.json](tests/ELabel.Tests/Data/official-operators.json) |
| 'Bottled for (…)' and 'bottled for (…) by (…)'; Irish takes the English, as 2019/33 has no Irish version | Article 46(2) of Delegated Regulation 2019/33; the file lists the languages that name the bottler first | [official-contract-bottling.json](tests/ELabel.Tests/Data/official-contract-bottling.json) |
| Manufacturer and importer heading the packaging contact | Article 3(1), points (13) and (17), of Regulation 2025/40; the nominative where the Czech and Finnish definitions use another case | [official-ppwr-operators.json](tests/ELabel.Tests/Data/official-ppwr-operators.json) |
| Raw materials | Article 48a of Delegated Regulation 2019/33 | [official-raw-materials.json](tests/ELabel.Tests/Data/official-raw-materials.json) |
| Packaging gases particulars | Article 48a(6) of Delegated Regulation 2019/33 | [official-packaging-gases.json](tests/ELabel.Tests/Data/official-packaging-gases.json) |
| Organic certification | Annex IV of Regulation 2018/848 | [official-organic-terms.json](tests/ELabel.Tests/Data/official-organic-terms.json) |
| Country of origin, introduced by the title of Article 45 | Article 45 of Delegated Regulation 2019/33; country names from the [Country authority table](https://op.europa.eu/en/web/eu-vocabularies/concept-scheme/-/resource?uri=http://publications.europa.eu/resource/authority/country) of the Publications Office | [official-provenance.json](tests/ELabel.Tests/Data/official-provenance.json), [country-names.json](Resources/Countries/country-names.json) |
| Country of origin of the main wine countries (AT, BG, DE, ES, FR, GR, HR, HU, IT, PT, RO, SI) as 'product of (…)', the country inflected as each language requires | Article 45(1)(a) of Delegated Regulation 2019/33; the notes in the file mark the Greek, Italian and Maltese articles and the English used for Irish | [provenance.json](Resources/Countries/provenance.json) |
| Oenological substances | Annex I Part A Table 2 of Delegated Regulation 2019/934 | [official-oenological-substances.json](tests/ELabel.Tests/Data/official-oenological-substances.json) |
| Sucrose, also shown for an ingredient named sugar | Annex II Section A of Delegated Regulation 2019/934 | [official-sucrose.json](tests/ELabel.Tests/Data/official-sucrose.json) |
| Wine categories | Annex VII Part II of Regulation 1308/2013 | [official-wine-categories.json](tests/ELabel.Tests/Data/official-wine-categories.json) |
| De-alcoholised and partially de-alcoholised | Article 119(1)(a) of Regulation 1308/2013 | [official-dealcoholisation.json](tests/ELabel.Tests/Data/official-dealcoholisation.json) |
| Minimum alcoholic strength of each category that may be de-alcoholised (English only, as it holds numbers) | Annex VII Part II of Regulation 1308/2013 | [official-category-minima.json](tests/ELabel.Tests/Data/official-category-minima.json) |

## Reading a term from EUR-Lex

Each data file names the consolidated version it was read from (its CELEX number) and how it was read. To read a new group from EUR-Lex:

1. Open the consolidated version in each language at `https://eur-lex.europa.eu/legal-content/<LANGUAGE>/TXT/HTML/?uri=CELEX:<number>` in a browser. EUR-Lex answers scripted downloads with a placeholder page, so read the page the browser shows.
2. Take the text from the page itself (`document.body.innerText`, or the cells of the table), anchored on something every version shares, such as a row number or a reference to another act, never on words of one language.
3. Take each language's term from its own version. Versions differ in more than words: quotation marks, numbering (`1.`, `(1)`, `1,1`), number and case (a word named inside a sentence may come declined: the label then uses its nominative and notes the law's form), and now and then a typo or a term borrowed from another language. Keep what the law prints, and say in the data file what you corrected.
4. Compare the versions with each other (a diff, or a hash of lists that should match) before trusting one of them, and record the ones that differ.
5. When a language has no version of the act (Delegated Regulation 2019/33 has no Irish one), the glossary uses the English term and marks it with a note.

## Correcting a translation

To correct or add a translation, open a pull request that edits the glossary or the resource file and cites the EUR-Lex text (CELEX number and article or annex) it comes from. Proofreading by native speakers is a big help, above all for the forms the law does not give and for the sentences it does not define.
