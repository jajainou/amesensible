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
            paths.Select(path => new XElement(Sitemap + "url", new XElement(Sitemap + "loc", site + path))));

        return Content($"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n{urlSet}", "application/xml; charset=utf-8");
    }
}
