using System.Xml.Linq;
using AmeSensible.Application.Queries.DistributionPoints;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace AmeSensible.Api.Controllers;

/// <summary>The public pages of the site, for the search engines (announced by robots.txt).</summary>
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class SitemapController(ISender sender, IConfiguration configuration) : ControllerBase
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    /// <summary>Same addresses as the links of SeoService (site): each language has its own, with ?lang=.</summary>
    private static readonly string[] Languages = ["fr", "en", "nl", "de"];

    [HttpGet("/sitemap.xml")]
    [OutputCache(Duration = 3600)]
    public async Task<ContentResult> Get(CancellationToken cancellationToken)
    {
        var site = configuration["PublicUrl"] is { Length: > 0 } publicUrl
            ? publicUrl.TrimEnd('/')
            : $"{Request.Scheme}://{Request.Host}";
        var pointIds = await sender.Send(new GetPublishedDistributionPointIdsQuery(), cancellationToken);

        string[] paths = ["/", "/distribution-points", .. pointIds.Select(id => $"/distribution-points/{id}")];
        var urlSet = new XElement(Sitemap + "urlset",
            new XAttribute(XNamespace.Xmlns + "xhtml", Xhtml),
            paths.SelectMany(path => Addresses(site + path)));

        return Content($"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n{urlSet}", "application/xml; charset=utf-8");
    }

    /// <summary>The address of a page and those of its translations: each one lists all the others.</summary>
    private static IEnumerable<XElement> Addresses(string page)
    {
        (string Language, string Address)[] versions =
            [("x-default", page), .. Languages.Select(language => (language, $"{page}?lang={language}"))];

        return versions.Select(version => new XElement(Sitemap + "url",
            new XElement(Sitemap + "loc", version.Address),
            versions.Select(v => new XElement(Xhtml + "link",
                new XAttribute("rel", "alternate"),
                new XAttribute("hreflang", v.Language),
                new XAttribute("href", v.Address)))));
    }
}
