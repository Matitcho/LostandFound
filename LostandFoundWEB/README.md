# School Lost & Found (ASP.NET Core MVC, .NET 8, EF Core 8, SQL Server)

1. Create (or open) the project from the template **ASP.NET Core Web App (Model-View-Controller)**, .NET 8.
   Namespace is already LostandFoundWEB.
2. Copy these files over the project, replacing `Program.cs`, `appsettings.json`, `Views/_ViewImports.cshtml`,
   `Views/_ViewStart.cshtml`, `Views/Shared/_Layout.cshtml`, `wwwroot/css/site.css` and `wwwroot/js/site.js`.
   Keep the template's `Models/ErrorViewModel.cs`, `Views/Shared/Error.cshtml`,
   `Views/Shared/_ValidationScriptsPartial.cshtml` and `wwwroot/lib`.
   Delete `Views/Home/Privacy.cshtml` if you like (the nav no longer links to it).
3. Add the NuGet packages listed in `LostandFoundWEB.csproj`.
4. Edit `ConnectionStrings:DefaultConnection` in `appsettings.json`.
5. Create the database:
       dotnet ef migrations add InitialCreate
   (Package Manager Console: `Add-Migration InitialCreate`). The app applies migrations and seeds data on startup.
6. Run. Sign in as the seeded administrator (`SeedAdmin` in appsettings.json): admin@school.edu / Admin@12345
   - change this password before deploying.
