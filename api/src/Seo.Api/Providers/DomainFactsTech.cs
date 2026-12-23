using System.Text.RegularExpressions;

namespace Seo.Api.Providers;

/// <summary>A tool seen on a page, and the clue that gave it away.</summary>
public record SiteTool(string Name, string Kind, string Sign);

/// <summary>Our own short list of well-known signs in a home page's headers and HTML. A miss means "not seen", never "not used".</summary>
public static class DomainFactsTech
{
    // Script and stylesheet addresses are matched inside src/href, so a page that only writes about a tool doesn't count.
    static string Asset(string part) => $"""(?:src|href)\s*=\s*["'][^"']*(?:{part})""";
    static string Generator(string name) => $"""<meta[^>]+name=["']generator["'][^>]+content=["']{name}""";

    static readonly (string Name, string Kind, bool Header, string Pattern, string Sign)[] Signs =
    [
        ("WordPress", "Website system", false, Asset("/wp-content/|/wp-includes/") + "|" + Generator("WordPress"), "WordPress files"),
        ("Shopify", "Online shop", false, Asset("cdn\\.shopify\\.com") + "|Shopify\\.theme", "Shopify files"),
        ("WooCommerce", "Online shop", false, Asset("/plugins/woocommerce/"), "WooCommerce files"),
        ("Magento", "Online shop", false, Asset("/static/version\\d+/frontend/") + "|data-mage-init", "Magento files"),
        ("PrestaShop", "Online shop", false, Generator("PrestaShop") + "|var prestashop\\s*=", "PrestaShop code"),
        ("BigCommerce", "Online shop", false, Asset("cdn\\d*\\.bigcommerce\\.com"), "BigCommerce files"),
        ("Wix", "Website builder", false, Asset("static\\.parastorage\\.com|static\\.wixstatic\\.com") + "|" + Generator("Wix"), "Wix files"),
        ("Squarespace", "Website builder", false, Asset("squarespace-cdn\\.com|static1\\.squarespace\\.com"), "Squarespace files"),
        ("Webflow", "Website builder", false, "data-wf-site=|" + Generator("Webflow"), "Webflow page mark"),
        ("Blogger", "Website system", false, Generator("blogger"), "generator tag"),
        ("Ghost", "Website system", false, Generator("Ghost"), "generator tag"),
        ("Drupal", "Website system", false, Generator("Drupal") + "|data-drupal-", "Drupal page mark"),
        ("Joomla", "Website system", false, Generator("Joomla"), "generator tag"),
        ("Hugo", "Website system", false, Generator("Hugo"), "generator tag"),
        ("Next.js", "Code framework", false, "id=\"__NEXT_DATA__\"|" + Asset("/_next/static/"), "Next.js files"),
        ("Nuxt", "Code framework", false, "window\\.__NUXT__|" + Asset("/_nuxt/"), "Nuxt files"),
        ("Gatsby", "Code framework", false, "id=\"___gatsby\"", "Gatsby page mark"),
        ("Angular", "Code framework", false, "\\sng-version=", "Angular page mark"),
        ("Laravel", "Code framework", true, "set-cookie:.*laravel_session", "Laravel cookie"),
        ("ASP.NET", "Code framework", true, "x-aspnet|x-powered-by: asp\\.net|set-cookie:.*\\.AspNetCore\\.", "server header"),
        ("PHP", "Code language", true, "x-powered-by: php|set-cookie:.*PHPSESSID", "server header"),
        ("jQuery", "Code library", false, Asset("jquery[-.\\d]*(?:\\.min)?\\.js"), "jQuery script"),
        ("Bootstrap", "Design library", false, Asset("bootstrap(?:\\.bundle)?(?:\\.min)?\\.(?:css|js)"), "Bootstrap file"),
        ("Google Analytics", "Visitor statistics", false, Asset("googletagmanager\\.com/gtag/js\\?id=G-|google-analytics\\.com/analytics\\.js") + "|gtag\\(\\s*['\"]config['\"]\\s*,\\s*['\"](?:G|UA)-", "Analytics code"),
        ("Google Tag Manager", "Tag manager", false, "googletagmanager\\.com/(?:gtm\\.js|ns\\.html)|['\"]GTM-[A-Z0-9]{4,}['\"]", "Tag Manager code"),
        ("Google Ads", "Advertising", false, "['\"]AW-\\d{6,}|" + Asset("googleadservices\\.com"), "Ads conversion code"),
        ("Google AdSense", "Advertising", false, Asset("pagead2\\.googlesyndication\\.com"), "AdSense script"),
        ("Meta Pixel", "Advertising", false, "connect\\.facebook\\.net/[^\"']+/fbevents\\.js", "Meta Pixel code"),
        ("TikTok Pixel", "Advertising", false, "analytics\\.tiktok\\.com/i18n/pixel", "TikTok Pixel code"),
        ("Microsoft Clarity", "Visitor statistics", false, "clarity\\.ms/tag/", "Clarity code"),
        ("Hotjar", "Visitor statistics", false, "static\\.hotjar\\.com", "Hotjar code"),
        ("Plausible", "Visitor statistics", false, Asset("plausible\\.io/js/"), "Plausible script"),
        ("Matomo", "Visitor statistics", false, "matomo\\.js|piwik\\.js", "Matomo script"),
        ("PostHog", "Visitor statistics", false, "posthog\\.init\\(", "PostHog code"),
        ("HubSpot", "Marketing", false, Asset("js\\.hs-scripts\\.com|js\\.hsforms\\.net"), "HubSpot script"),
        ("Mailchimp", "Marketing", false, Asset("chimpstatic\\.com") + "|list-manage\\.com/subscribe", "Mailchimp code"),
        ("Intercom", "Chat", false, "widget\\.intercom\\.io", "Intercom code"),
        ("Tawk.to", "Chat", false, "embed\\.tawk\\.to", "Tawk.to code"),
        ("Crisp", "Chat", false, "client\\.crisp\\.chat", "Crisp code"),
        ("Zendesk", "Chat", false, "static\\.zdassets\\.com", "Zendesk code"),
        ("Stripe", "Payments", false, Asset("js\\.stripe\\.com"), "Stripe script"),
        ("PayPal", "Payments", false, Asset("paypal\\.com/sdk/js|paypalobjects\\.com"), "PayPal files"),
        ("reCAPTCHA", "Spam protection", false, Asset("google\\.com/recaptcha/"), "reCAPTCHA script"),
        ("Yoast SEO", "SEO plugin", false, "Yoast SEO", "Yoast comment"),
        ("Rank Math", "SEO plugin", false, "Rank Math", "Rank Math comment"),
        ("Cloudflare", "Delivery network", true, "^cf-ray:|^server: cloudflare", "server header"),
        ("Fastly", "Delivery network", true, "^x-served-by: cache-|^x-fastly", "server header"),
        ("Amazon CloudFront", "Delivery network", true, "^x-amz-cf-id:", "server header"),
        ("Vercel", "Hosting", true, "^x-vercel-id:|^server: vercel", "server header"),
        ("Netlify", "Hosting", true, "^x-nf-request-id:|^server: netlify", "server header"),
        ("GitHub Pages", "Hosting", true, "^server: github\\.com", "server header"),
        ("nginx", "Web server", true, "^server: nginx", "server header"),
        ("Apache", "Web server", true, "^server: apache", "server header"),
        ("LiteSpeed", "Web server", true, "^server: litespeed", "server header"),
        ("Microsoft IIS", "Web server", true, "^server: microsoft-iis", "server header"),
    ];

    /// <param name="headers">One "name: value" per line.</param>
    public static List<SiteTool> Match(string headers, string html) =>
        Signs.Where(s =>
        {
            try { return Regex.IsMatch(s.Header ? headers : html, s.Pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline, TimeSpan.FromMilliseconds(500)); }
            catch (RegexMatchTimeoutException) { return false; }
        }).Select(s => new SiteTool(s.Name, s.Kind, s.Sign)).ToList();
}
