using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.DAL.Repositories
{
    /// <summary>
    /// Repository quản lý công ty
    /// </summary>
    public class CompanyRepository
    {
        private readonly JobMarketDbContext _context;

        public CompanyRepository(JobMarketDbContext context)
        {
            _context = context;
        }

        // Lấy company theo UserID (employer)
        public async Task<Company?> GetByUserIdAsync(int userId)
        {
            return await _context.Companies.FirstOrDefaultAsync(c => c.UserID == userId);
        }

        // Thêm company mới
        public async Task<Company> AddAsync(Company company)
        {
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            return company;
        }
    }
}
