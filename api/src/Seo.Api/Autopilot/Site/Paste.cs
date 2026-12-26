namespace Seo.Api.Autopilot;

/// <summary>The exact text to paste, and where, for websites we can't write to.</summary>
public static class Paste
{
    static string Where(string platform) => platform switch
    {
        "Shopify" => "In Shopify: open the product, page or post, then \"Edit website SEO\" near the bottom.",
        "Wix" => "In Wix: open the page, then Page settings, SEO basics.",
        "Squarespace" => "In Squarespace: open the page settings, then SEO.",
        "Webflow" => "In Webflow: open the page settings, then SEO settings, and publish.",
        "WordPress" => "In WordPress: open the page or post and look for the SEO box under the text.",
        _ => "Where: your website's page settings, often called SEO, or the <head> part of the page.",
    };

    /// <param name="old">The copy from before, when this puts it back.</param>
    public static string Text(PageEdit edit, PageSnapshot? old, string? url, string platform, bool undo)
    {
        var lines = new List<string>();
        if (edit.Create is { } create)
        {
            if (undo) lines.Add($"Take the article \"{create.Title}\" offline (save it as a draft; do not delete it).");
            else
            {
                lines.Add($"Make a new {(create.Publish ? "blog post" : "draft blog post")} with this title:\n{create.Title}");
                if (create.SeoTitle is not null) lines.Add("Title for Google:\n" + create.SeoTitle);
                if (create.SeoDescription is not null) lines.Add("Description for Google:\n" + create.SeoDescription);
                lines.Add("Text (paste it in the code or HTML view):\n" + create.Html);
            }
        }
        else
        {
            lines.Add($"On {url}:");
            if (edit.SeoTitle is not null) lines.Add("Set the page title to:\n" + (undo ? old?.SeoTitle : edit.SeoTitle));
            if (edit.SeoDescription is not null) lines.Add(undo && string.IsNullOrEmpty(old?.SeoDescription) ? "Make the page description empty again." : "Set the page description to:\n" + (undo ? old?.SeoDescription : edit.SeoDescription));
            if (edit.Html is not null) lines.Add("Replace the text of the page with:\n" + (undo ? old?.Html : edit.Html));
            if (edit.JsonLd is not null) lines.Add((undo ? "Remove this from the page again:\n" : "Add this to the head of the page:\n") + $"<script type=\"application/ld+json\">{edit.JsonLd}</script>");
        }
        lines.Add(Where(platform));
        lines.Add("Then press \"I did it, check\".");
        return string.Join("\n\n", lines);
    }
}
