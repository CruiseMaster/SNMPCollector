using System;
using System.Collections.Generic;
using System.Text;

namespace SNMPCollectorCore
{
    public interface ISnmpDbWriter
    {
        Task SaveAsync(SNMPMessage message);
    }

    public record SnmpMessage(
        string SourceIp,
        DateTime ServerTime,
        DateTime DeviceTime,
        string TrapOid,
        string Variables);
}