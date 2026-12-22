<div align="center">
<picture><img src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/wwwroot/img/icon.png" width="100" height="100" alt="Open E-Label icon"></picture>
</div>

<br/>

[![GitHub License](https://img.shields.io/github/license/filipecarneiro/ELabel)](https://github.com/filipecarneiro/ELabel/blob/main/LICENSE.txt)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10.0-blue)](https://learn.microsoft.com/en-us/aspnet/core/?view=aspnetcore-10.0)
[![Docker Image](https://img.shields.io/badge/Docker-Image-blue)](https://hub.docker.com/r/fcarneiro/elabel)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](https://makeapullrequest.com)

# Open E-Label

Open-source solution for **electronic labels** on **wine** bottles.

The Open E-Label project aims to provide a standardized and open-source solution for **QR Code** labeling on products sold within the European Union. This initiative seeks to enhance transparency, efficiency, and information accessibility in the wine industry.

Electronic labels provide ***allergy***, ***energy***, ***ingredient*** and ***nutritional information*** to consumers.

We believe that technology to provide non-commercial nutrition information to benefit consumers should be made available for free.

<p>
<picture><img title="Bulgarian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/bg.svg" alt="Bulgarian" /></picture>
<picture><img title="Croatian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/hr.svg" alt="Croatian" /></picture>
<picture><img title="Czech" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/cz.svg" alt="Czech" /></picture>
<picture><img title="Danish" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/dk.svg" alt="Danish" /></picture>
<picture><img title="Dutch" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/nl.svg" alt="Dutch" /></picture>
<picture><img title="English" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/gb.svg" alt="English" /></picture>
<picture><img title="Estonian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/ee.svg" alt="Estonian" /></picture>
<picture><img title="Finnish" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/fi.svg" alt="Finnish" /></picture>
<picture><img title="French" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/fr.svg" alt="French" /></picture>
<picture><img title="German" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/de.svg" alt="German" /></picture>
<picture><img title="Greek" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/gr.svg" alt="Greek" /></picture>
<picture><img title="Hungarian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/hu.svg" alt="Hungarian" /></picture>
<picture><img title="Irish" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/ie.svg" alt="Irish" /></picture>
<picture><img title="Italian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/it.svg" alt="Italian" /></picture>
<picture><img title="Latvian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/lv.svg" alt="Latvian" /></picture>
<picture><img title="Lithuanian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/lt.svg" alt="Lithuanian" /></picture>
<picture><img title="Maltese" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/mt.svg" alt="Maltese" /></picture>
<picture><img title="Polish" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/pl.svg" alt="Polish" /></picture>
<picture><img title="Portuguese" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/pt.svg" alt="Portuguese" /></picture>
<picture><img title="Romanian" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/ro.svg" alt="Romanian" /></picture>
<picture><img title="Slovak" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/sk.svg" alt="Slovak" /></picture>
<picture><img title="Slovene" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/si.svg" alt="Slovene" /></picture>
<picture><img title="Spanish" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/es.svg" alt="Spanish" /></picture>
<picture><img title="Swedish" width="32" height="18" src="https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docs/static/img/flags/se.svg" alt="Swedish" /></picture>
</p>

## 🧾 Features

- **Electronic labelling**: a QR code on the bottle opens the label, with the ingredient list, the nutrition declaration and the other particulars the EU requires.
- **24 languages, in the words of the law**: every term EU law defines is the wording of the official text in that language, checked by the tests against EUR-Lex (see [Translation](#translation)).
- **Accessible**: the public label is checked with axe against WCAG 2.2 AA, in light and dark themes and from 320 px wide; it follows the system theme and lets the visitor choose another.
- **Secure by default**: a strict Content Security Policy, no inline scripts or styles, sign-in required everywhere but the labels, and a rate-limited login.
- **Wine categories and de-alcoholised wines**: the label names the category of Annex VII Part II of Regulation 1308/2013 that Article 119 covers, then the term "de-alcoholised" or "partially de-alcoholised" of its Article 119(1)(a), then the colour. The admin refuses a de-alcoholised wine above 0,5 % vol., and a partially de-alcoholised one at or above the minimum of its category, worked out from the wine-growing zone and PDO or PGI. For sparkling (point 4) and quality sparkling wine (point 5) that minimum is the total strength the act sets for the cuvée, and for aerated sparkling wine (point 7) the one of the wine it is made from, since those points set no actual strength of their own.
- **Dashboard**: the admin opens on the counts of products and ingredients, the labels that still lack energy, ingredients, a name for an ingredient in some language, an image or an EAN (each linked to where it is filled in), the products changed last and the labels visited most in the last 30 days. Visits are counted per label and per day, with no address, cookie or user agent stored; requests other than GET, crawlers, link previews and signed-in users are left out.
- **PDF/A export**: the product page of the admin downloads the label as an A4 PDF/A-2U in the language chosen, worded and laid out as the public page, for filing with a certification body such as the CVRVV.

## 📖 EU Regulations

Last reviewed in December 2026. Links point to the latest consolidated version on EUR-Lex.

### Wine labelling

Regulations of the European Parliament and of the Council:

- [EU 1308/2013](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02013R1308-20260818) establishing a common organisation of the markets in agricultural products (**wine labelling**, Articles 119 to 122), amended by:
	- [EU 2021/2117](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32021R2117) introducing the ingredient list, the nutrition declaration and the electronic label, applicable since 8 December 2023
	- [EU 2026/471](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32026R0471) (**wine package**), in force since 18 March 2026: from 19 September 2027 the terms "alcohol-free" and "reduced alcohol" and the indication "produced by de-alcoholisation" replace today's "de-alcoholised" and "partially de-alcoholised", and products intended solely for export need no ingredient list or nutrition declaration; it also empowers the Commission to set a common pictogram and layout for the electronic label, in delegated acts not yet adopted. The label uses today's terms until a later version switches to the new ones
- [EU 251/2014](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02014R0251-20260318) on the definition, description, presentation, labelling and the protection of geographical indications of aromatised wine products (**aromatised wine labelling**)
- [EU 1169/2011](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02011R1169-20250401) on the provision of food information to consumers (**food labelling**)
- [EU 2024/1143](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02024R1143-20260318) on geographical indications for wine, spirit drinks and agricultural products, repealing [EU 1151/2012](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02012R1151-20220608) from 13 May 2024
- [EU 2018/848](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02018R0848-20250325) on organic production and labelling of organic products (**organic** terms of Annex IV)
- [EU 228/2013](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02013R0228-20250627) laying down specific measures for agriculture in the outermost regions of the Union

Commission Delegated Regulations:

- [EU 2019/33](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0033-20250118) on protected designations of origin, geographical indications, traditional terms, **labelling and presentation** in the wine sector (compulsory particulars, bottler and producer indications, sugar content terms). Under Article 46(2) a wine bottled on contract is headed "bottled for (…)", or "bottled for (…) by (…)" when the bottler is named too, with both names where each language puts them; the place of bottling, required when it is elsewhere, is introduced by a phrase the act does not word, a translation awaiting review by native speakers. A code of Article 46(5) may stand in for one indication, and the free additional information sits in its own block after the operators
- [EU 2019/934](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0934-20241229) on oenological practices, including the additives and processing aids that may appear in the ingredient list

### Packaging and packaging waste

- [EU 2025/40](https://eur-lex.europa.eu/eli/reg/2025/40/oj/eng) on packaging and packaging waste (**PPWR**), applicable since 12 August 2026 and repealing Directive 94/62/EC:
	- Articles 15(6) and 18(3): the manufacturer's (or importer's) name, registered trade name or trademark, a single postal address and, where available, an electronic contact, shown on the packaging or through a QR code or another data carrier. The e-label shows them in their own block, headed by the term Article 3(1), point (13) or (17), defines in each language, apart from the food business operator as Article 15(7) requires; the product form can reuse the operator's details when both are the same company. The registered trade name or trademark has its own field, which an importer must fill; Article 18(3) asks the importer to give these details on the packaging itself, the e-label serving only where that is not possible
	- Article 12: harmonised material composition (sorting) label, printed on the packaging from 12 August 2028 or 24 months after the implementing act, whichever is later. The act, due by 12 August 2026, is not adopted yet, so ELabel does not model it; national sorting labels such as Italy's must give way to it
	- Article 12(5): information given through a data carrier must not be shown with sales or marketing content, and only the personal data needed to give access to it may be collected

### Notes

- [C/2023/1190](https://eur-lex.europa.eu/legal-content/EN/TXT/PDF/?uri=OJ:C_202301190) Questions and answers on the implementation of new EU wine labelling provisions
- [C/2024/694](https://eur-lex.europa.eu/eli/C/2024/694/oj/eng) Questions and answers on the de-alcoholisation of wines
- [Guidance document](https://food.ec.europa.eu/system/files/2016-10/labelling_nutrition-vitamins_minerals-guidance_tolerances_1212_en.pdf) Guidance document on the tolerances for nutrition labelling purposes
- [Guidance table](https://food.ec.europa.eu/system/files/2016-10/labelling_nutrition-vitamins_minerals-guidance_tolerances_summary_table_012013_en.pdf) Guidance document tolerances: Simplified summary table
- [PPWR FAQ](https://environment.ec.europa.eu/publications/faq-packaging-and-packaging-waste-regulation-ppwr_en) Frequently asked questions on the Packaging and Packaging Waste Regulation
- [C/2026/3084](https://eur-lex.europa.eu/eli/C/2026/3084/oj/eng) Guidance document for Regulation (EU) 2025/40 on packaging and packaging waste (who the manufacturer is; scope of the harmonised labelling)

## 📱 How to Use

1. Scan the QR code on the wine bottle with a QR code scanner.
2. The E-label for the wine will be displayed on your device.
3. Choose another language, or a light or dark theme, at the top of the label.

## 🏃 Build & Run locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and SQL Server LocalDB (installed with Visual Studio), which the Development connection string uses.

1. Clone this repository to a local folder
1. Set the admin password, which the app requires to start: `dotnet user-secrets set ADMIN_PASSWORD "<your password>"` (or the environment variable `ELABEL_ADMIN_PASSWORD`)
1. Open `ELabel.sln` in Visual Studio and start the project, or run `dotnet run`
1. Sign in at `/Admin` as `Admin` with that password

`dotnet test ELabel.sln` runs the tests. The integration tests start SQL Server in a container, so they need Docker.

## 🚀 Deployment

The web app can be deployed using the [published Docker image](https://hub.docker.com/r/fcarneiro/elabel). Here are the steps to run it with Docker compose:

1. Create a new directory and download the `docker-compose.yml` sample:

    ```shell
    mkdir elabel && cd elabel
    wget https://raw.githubusercontent.com/filipecarneiro/ELabel/main/docker-compose.yml
    ```

2. Write your passwords to an `.env` file. Choose your own: SQL Server requires a strong password, and the admin password needs at least 8 characters. The app does not start without `ADMIN_PASSWORD`:

    ```shell
    echo "MSSQL_SA_PASSWORD=<your database password>" >> .env
    echo "ADMIN_PASSWORD=<your admin password>" >> .env
    ```

3. Start all containers:

    ```shell
    docker compose pull
    docker compose up -d
    ```

4. View the logs:

    ```shell
    docker compose logs -f
    ```

`db` takes some time on the first start; the app waits until the database answers its health check. `http://<host>/healthz` answers 200 once the app reaches the database.

When you see something like `Now listening on: http://[::]:8080` on the log, open your browser with the server name or IP address and sign in at `/Admin` as `Admin`. At every start the app sets the Admin password to `ADMIN_PASSWORD` and removes any other account, so the admin is the only one who can sign in.

The producer's choices are environment variables of the `app` service:

| Variable | Values | Default |
|---|---|---|
| `Producer__Name` | The producer's name, written as the operator of a product that has none and as the author of its PDF | |
| `Producer__IngredientListFormat` | `Parentheses`, `Colon` or `ENumber`: how an additive follows its category | `Parentheses` |
| `Producer__NegligibleNutrients` | `Table` keeps every nutrient in the nutrition table; `Statement` replaces those present in negligible amounts with the sentence of Article 34(5) of Regulation 1169/2011 | `Table` |

### Behind a reverse proxy

The app listens on HTTP and expects a reverse proxy to end TLS:

- The proxy redirects HTTP to HTTPS and sends `Strict-Transport-Security`; the app sends neither.
- The app sends its own `Content-Security-Policy` (on the public pages), `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy` and `Permissions-Policy`. The proxy must not add them again, or browsers receive two values.
- The app trusts `X-Forwarded-For` and `X-Forwarded-Proto` only from the proxy, so the login limit counts each visitor's own address. Name the proxy with `KnownProxy` (one IP address) or `KnownNetworks` (comma-separated CIDR ranges; by default the private ranges `10.0.0.0/8`, `172.16.0.0/12` and `192.168.0.0/16`).

## 🙋 Contributing

Contributions are welcome! Please read our [contributing guidelines](https://github.com/filipecarneiro/ELabel/blob/main/CONTRIBUTING.md) before getting started.

### Translation

The label is shown in the 24 official languages of the European Union. Its translations live in the code, in two places:

- **Base terms**, such as the ingredient categories, are in the glossary [Resources/Glossary/glossary.json](https://github.com/filipecarneiro/ELabel/blob/main/Resources/Glossary/glossary.json). Each term lists, per language, its grammatical forms (singular and plural, and later case and gender) and names the `official` one, copied from the source act.
- **Whole sentences**, such as headings and warnings, are in [Resources/SharedResource.resx](https://github.com/filipecarneiro/ELabel/blob/main/Resources/SharedResource.resx) for English and `Resources/SharedResource.<language>.resx` for the others. A sentence is translated whole; it never composes a glossary term.

Wherever EU law defines a term, its translation must be the wording of the official text in that language, taken from [EUR-Lex](https://eur-lex.europa.eu/), where every language version is equally authentic. This applies, for example, to:

- the ingredient categories, from Annex VII Part C of [Regulation (EU) No 1169/2011](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02011R1169-20250401) and, for wine, Annex I Part A Table 2 of [Delegated Regulation (EU) 2019/934](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0934-20241229);
- the wine particulars of [Delegated Regulation (EU) 2019/33](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:02019R0033-20250118), such as "Bottled in a protective atmosphere".

The law gives one form of each term, and not always the same number in every language: the Italian text of Regulation 1169/2011 uses the plural where the English uses the singular. The label shows the official form; the other forms are translations that await review by native speakers, and the test output lists them per language.

A term the label writes inside a sentence, such as a category, an ingredient or a nutrient in a list, is kept as running text: it loses the capital that starts its table cell or title, except in German, where nouns keep it, and where it starts with a place name ("Aleppo pine resin"). The label capitalises only the first letter of the list. A producer who also bottles is introduced by both indications of Article 46 of Delegated Regulation 2019/33, grouped as its paragraph 5 allows, with a last word they share written once ("produced and bottled by"); in Greek and Croatian, whose two indications differ in grammar, the group is reworded, a translation awaiting review by native speakers. Where the act follows a name with an alternative in parentheses (Polish "wartość energetyczna (energia)"), the label keeps the first wording. When nutrients are negligible and the producer sets `Producer__NegligibleNutrients` to `Statement`, the label writes the sentence of Article 34(5) of Regulation 1169/2011 as the act words it, with the nutrients in its gap and in the case the gap governs ("Sudėtyje yra labai mažas riebalų, druskos kiekis"); those declined forms are translations awaiting review by native speakers.

An ingredient whose name the law defines, such as an allergen of Annex I Part A of Delegated Regulation 2019/33, an oenological substance of Table 2 of Delegated Regulation 2019/934, a raw material of Article 48a of Delegated Regulation 2019/33, or sucrose, shows the glossary's official name, ahead of the translations stored with the ingredient; every other ingredient keeps its stored translations.

The tests check, in every language, each group of terms against the official text kept in [tests/ELabel.Tests/Data](https://github.com/filipecarneiro/ELabel/tree/main/tests/ELabel.Tests/Data), so a translation that drifts from the law fails the build:

| Terms | Source | Kept in |
|---|---|---|
| Heading of the list of ingredients | Article 18(1) of Regulation 1169/2011 | [official-ingredients-heading.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-ingredients-heading.json) |
| Ingredient categories | Annex VII Part C of Regulation 1169/2011 | [official-ingredient-categories.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-ingredient-categories.json) |
| Heading and 'per 100 ml' caption of the nutrition table | Chapter IV Section 3 and Article 32 of Regulation 1169/2011 | [official-nutrition-heading.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-nutrition-heading.json) |
| 'Per portion' column of the nutrition table, beside 'per 100 ml' when the portion is not 100 ml | Article 33 of Regulation 1169/2011 | [official-nutrition-portion.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-nutrition-portion.json) |
| Statement replacing negligible nutrients beside the nutrition table | Article 34(5) of Regulation 1169/2011 | [official-negligible-amounts.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-negligible-amounts.json) |
| Rows of the nutrition table | Annex XV of Regulation 1169/2011 | [official-nutrition-declaration.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-nutrition-declaration.json) |
| Sugar content | Annex III of Delegated Regulation 2019/33 | [official-sugar-content.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-sugar-content.json) |
| Allergens | Annex I Part A of Delegated Regulation 2019/33 | [official-allergen-terms.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-allergen-terms.json) |
| Bottler, packager, producer, vendor and importer indications | Article 46 of Delegated Regulation 2019/33 | [official-operators.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-operators.json) |
| 'Bottled for (…)' and 'bottled for (…) by (…)'; Irish takes the English, as 2019/33 has no Irish version | Article 46(2) of Delegated Regulation 2019/33; the file lists the languages that name the bottler first | [official-contract-bottling.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-contract-bottling.json) |
| Manufacturer and importer heading the packaging contact | Article 3(1), points (13) and (17), of Regulation 2025/40; the nominative where the Czech and Finnish definitions use another case | [official-ppwr-operators.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-ppwr-operators.json) |
| Raw materials | Article 48a of Delegated Regulation 2019/33 | [official-raw-materials.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-raw-materials.json) |
| Packaging gases particulars | Article 48a(6) of Delegated Regulation 2019/33 | [official-packaging-gases.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-packaging-gases.json) |
| Organic certification | Annex IV of Regulation 2018/848 | [official-organic-terms.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-organic-terms.json) |
| Country of origin, introduced by the title of Article 45 | Article 45 of Delegated Regulation 2019/33; country names from the [Country authority table](https://op.europa.eu/en/web/eu-vocabularies/concept-scheme/-/resource?uri=http://publications.europa.eu/resource/authority/country) of the Publications Office | [official-provenance.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-provenance.json), [country-names.json](https://github.com/filipecarneiro/ELabel/blob/main/Resources/Countries/country-names.json) |
| Country of origin of the main wine countries (AT, BG, DE, ES, FR, GR, HR, HU, IT, PT, RO, SI) as 'product of (…)', the country inflected as each language requires | Article 45(1)(a) of Delegated Regulation 2019/33; the notes in the file mark the Greek, Italian and Maltese articles and the English used for Irish | [provenance.json](https://github.com/filipecarneiro/ELabel/blob/main/Resources/Countries/provenance.json) |
| Oenological substances | Annex I Part A Table 2 of Delegated Regulation 2019/934 | [official-oenological-substances.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-oenological-substances.json) |
| Sucrose, also shown for an ingredient named sugar | Annex II Section A of Delegated Regulation 2019/934 | [official-sucrose.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-sucrose.json) |
| Wine categories | Annex VII Part II of Regulation 1308/2013 | [official-wine-categories.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-wine-categories.json) |
| De-alcoholised and partially de-alcoholised | Article 119(1)(a) of Regulation 1308/2013 | [official-dealcoholisation.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-dealcoholisation.json) |
| Minimum alcoholic strength of each category that may be de-alcoholised (English only, as it holds numbers) | Annex VII Part II of Regulation 1308/2013 | [official-category-minima.json](https://github.com/filipecarneiro/ELabel/blob/main/tests/ELabel.Tests/Data/official-category-minima.json) |

Each data file names the consolidated version it was read from (its CELEX number) and how it was read. To read a new group from EUR-Lex:

1. Open the consolidated version in each language at `https://eur-lex.europa.eu/legal-content/<LANGUAGE>/TXT/HTML/?uri=CELEX:<number>` in a browser. EUR-Lex answers scripted downloads with a placeholder page, so read the page the browser shows.
2. Take the text from the page itself (`document.body.innerText`, or the cells of the table), anchored on something every version shares, such as a row number or a reference to another act, never on words of one language.
3. Take each language's term from its own version. Versions differ in more than words: quotation marks, numbering (`1.`, `(1)`, `1,1`), number and case (a word named inside a sentence may come declined: the label then uses its nominative and notes the law's form), and now and then a typo or a term borrowed from another language. Keep what the law prints, and say in the data file what you corrected.
4. Compare the versions with each other (a diff, or a hash of lists that should match) before trusting one of them, and record the ones that differ.
5. When a language has no version of the act (Delegated Regulation 2019/33 has no Irish one), the glossary uses the English term and marks it with a note.

To correct or add a translation, open a pull request that edits the glossary or the resource file and cites the EUR-Lex text (CELEX number and article or annex) it comes from. Proofreading by native speakers is a big help, above all for the forms the law does not give and for the sentences it does not define.

## ⚖️ License

Open E-Label is open-source under the MIT license. See the [LICENSE file](https://github.com/filipecarneiro/ELabel/blob/main/LICENSE.txt) for more information.

The PDF export embeds the Noto Sans and Noto Sans Mono fonts, under the [SIL Open Font License 1.1](https://github.com/filipecarneiro/ELabel/blob/main/Resources/Fonts/OFL.txt).
