using LandData.Data;
using LandData.Models;
using Microsoft.EntityFrameworkCore;

namespace LandData.Services
{
    public class RegionService
    {
        public List<Region> GetAll()
        {
            using var db = new AppDbContext();
            return db.Regions
                .Include(r => r.Rules)
                    .ThenInclude(rule => rule.Links)
                .OrderBy(r => r.Code)
                .ToList();
        }

        public void UpdateRule(int ruleId, string? valueText, decimal? valueNumber,
                       DateTime? editionDate, string? comment, string? note)
        {
            using var db = new AppDbContext();

            var rule = db.RegionRules.Find(ruleId)
                       ?? throw new InvalidOperationException("Правило не найдено в базе.");

            rule.ValueText = valueText;
            rule.ValueNumber = valueNumber;
            rule.EditionDate = editionDate;
            rule.Comment = comment;
            rule.Note = note;
            rule.UpdatedAt = DateTime.Now;

            db.SaveChanges();
        }
    }
}