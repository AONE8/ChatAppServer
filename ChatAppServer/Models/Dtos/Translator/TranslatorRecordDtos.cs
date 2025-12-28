namespace ChatAppServer.Models.Dtos.Translator;

public record TranslatorTextResult(IEnumerable<TranslationsResult> Translations);
public record struct TranslationsResult(string Text, string To);
public record TranslateTextBulkResult(DetectedLangResult DetectedLanguage, IEnumerable<TranslationsResult> Translations);
public record struct DetectedLangResult(string Language, float Score);