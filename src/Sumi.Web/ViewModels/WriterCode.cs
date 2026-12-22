namespace Sumi.Web.ViewModels;

public static class WriterCode
{
    public const string Pattern = "[A-Za-z0-9\\-]{1,12}";
    public const string Error = "Kode penulis hanya boleh berisi huruf, angka, dan tanda hubung, maksimal 12 karakter.";
}
