using System;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Helpers;
using Models;

namespace Parikatan.Web.Controllers
{
    /// <summary>sitemap.xml, built from the database on every request so new products and posts appear by themselves.</summary>
    public class SiteMapGeneratorController : Controller
    {
        private DatabaseContext db = new DatabaseContext();

        [Route("sitemap.xml")]
        [Route("seo/sitemap")]
        public ActionResult Sitemap()
        {
            Sitemap sm = new Sitemap();

            Add(sm, "", 1.0, Location.eChangeFrequency.weekly);
            Add(sm, "product", 0.9, Location.eChangeFrequency.weekly);
            Add(sm, "blog", 0.8, Location.eChangeFrequency.weekly);
            Add(sm, "about", 0.5, Location.eChangeFrequency.yearly);
            Add(sm, "contact", 0.5, Location.eChangeFrequency.yearly);
            Add(sm, "pharmacies", 0.5, Location.eChangeFrequency.monthly);

            var products = db.Products.Where(p => p.IsDeleted == false && p.IsActive)
                .Select(p => new { p.Id, p.CreationDate, p.LastModifiedDate }).ToList();
            foreach (var p in products)
                Add(sm, "product/" + p.Id, 0.8, Location.eChangeFrequency.monthly, p.LastModifiedDate ?? p.CreationDate);

            // only groups that actually list a post
            var groups = db.BlogGroups
                .Where(g => g.IsDeleted == false && g.IsActive && g.UrlParam != null &&
                            db.Blogs.Any(b => b.BlogGroupId == g.Id && b.IsDeleted == false && b.IsActive))
                .Select(g => g.UrlParam).ToList();
            foreach (var group in groups.Where(g => g.Trim().Length > 0))
                Add(sm, "blog/" + group, 0.6, Location.eChangeFrequency.weekly);

            var posts = db.Blogs.Where(b => b.IsDeleted == false && b.IsActive && b.UrlParam != null)
                .Select(b => new { b.UrlParam, b.CreationDate, b.LastModifiedDate }).ToList();
            foreach (var b in posts.Where(b => b.UrlParam.Trim().Length > 0))
                Add(sm, "blog/post/" + b.UrlParam, 0.7, Location.eChangeFrequency.monthly, b.LastModifiedDate ?? b.CreationDate);

            return new XmlResult(sm);
        }

        private static void Add(Sitemap sm, string path, double priority, Location.eChangeFrequency frequency, DateTime? modified = null)
        {
            sm.Add(new Location
            {
                Url = SiteFormat.CanonicalUrl(path),
                // invariant culture: the request thread is Persian, and sitemap dates must be Gregorian
                LastModified = modified.HasValue ? modified.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
                Priority = priority,
                ChangeFrequency = frequency
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();
            base.Dispose(disposing);
        }
    }
}
