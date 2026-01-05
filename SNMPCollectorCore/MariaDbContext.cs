using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace SNMPCollectorCore
{
    public class MariaDbContext(string connectionString) : DbContext
    {
        public DbSet<SnmpMessageEntity> Messages { get; set; }

        private readonly string _connectionString = connectionString;

        protected override void OnConfiguring(DbContextOptionsBuilder options)
            => options.UseMySql(_connectionString, ServerVersion.AutoDetect(_connectionString));
    }
}