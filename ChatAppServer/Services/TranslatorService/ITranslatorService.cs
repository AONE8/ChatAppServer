namespace ChatAppServer.Services.TranslatorService;

public interface ITranslatorService
{
    Task<string> TranslateText(string langFrom, string langTo, string text);
    Task<IEnumerable<string>> TranslateTextBulk(string langTo, IEnumerable<string> texts);
}
