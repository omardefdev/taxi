using Net.Codecrete.QrCodeGenerator;

namespace Taxi.Modules.Admin.Api.Identity;

/// <summary>A QR code as one path of an SVG, so that the page needs no file and no script for it.</summary>
internal sealed class QrPicture
{
    /// <summary>The empty edge that a reader needs, in modules.</summary>
    private const int Border = 4;

    private QrPicture(int size, string path) => (Size, Path) = (size, path);

    /// <summary>The width of the whole picture, in modules.</summary>
    public int Size { get; }

    public string Path { get; }

    public static QrPicture Of(string text)
    {
        var code = QrCode.EncodeText(text, QrCode.Ecc.Medium);
        return new(code.Size + (2 * Border), code.ToGraphicsPath(Border));
    }
}
