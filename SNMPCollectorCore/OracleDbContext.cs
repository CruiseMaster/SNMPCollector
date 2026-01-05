using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace SNMPCollectorCore
{
    public class OracleDbContext(string connectionString) : DbContext
    {
        public DbSet<SnmpMessageEntity> Messages { get; set; }

        private readonly string _connectionString = connectionString;

        protected override void OnConfiguring(DbContextOptionsBuilder options)
            => options.UseOracle(_connectionString);
    }
}