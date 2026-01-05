using System;
using System.Collections.Generic;
using System.Text;

namespace SNMPCollectorCore
{
    public class SnmpMessageEntity
    {
        public Guid Id { get; set; }
        public string SourceIp { get; set; } = string.Empty;
        public DateTime ServerDateTime { get; set; }
        public ulong DeviceUpTime { get; set; }
        public string TrapOid { get; set; } = string.Empty;

        public string Variables { get; set; }
    }
}