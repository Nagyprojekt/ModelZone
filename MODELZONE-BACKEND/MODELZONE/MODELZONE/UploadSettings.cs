namespace MODELZONE.API;

// A feltöltött képek (pl. termékképek) mappája. Az UploadsController ide ment,
// a Program.cs pedig innen szolgálja ki /uploads alatt.
public static class UploadSettings
{
    public static string GetRootPath(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configured = configuration["Uploads:Path"];

        return string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "wwwroot", "uploads")
            : configured;
    }
}
