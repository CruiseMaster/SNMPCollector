using Lextm.SharpSnmpLib;
using Lextm.SharpSnmpLib.Messaging;
using Microsoft.Extensions.Primitives;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Text;

namespace SNMPCollectorCore
{
    public class MariaDbWriter : ISnmpDbWriter
    {
        private readonly string _connectionString;
        public MariaDbWriter(string connectionString) => _connectionString = connectionString;

        public async Task SaveAsync(SNMPMessage msg)
        {
            using var ctx = new MariaDbContext(_connectionString);

            try
            {
                await ctx.Database.EnsureCreatedAsync();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }


            foreach (var message in msg.Messages)
            {
                var variableString = new StringBuilder();
                var variables = message.Variables();
                foreach (var variable in variables)
                {
                    if (variableString.ToString().Equals(string.Empty))
                    {
                        variableString.Append($"{variable.Id.ToString()}:{variable.Data.ToString()}");
                    }
                    else
                    {
                        variableString.Append($",{variable.Id.ToString()}:{variable.Data.ToString()}");
                    }
                }

                ulong deviceTime = 0;
                string trapOID = string.Empty;

                switch (message.Version)
                {
                    case VersionCode.V1:
                        if (message.Scope.Pdu is TrapV1Pdu pdu)
                        {
                            trapOID = $"{pdu.Enterprise}{pdu.Generic}{pdu.Specific}";
                            deviceTime = pdu.TimeStamp.ToUInt32();
                        }

                        break;

                    case VersionCode.V2:
                        if (message.Scope.Pdu is TrapV2Pdu pdu2)
                        {
                            if (message is TrapV2Message message2)
                            {
                                var trapOidVar = message2.Variables().FirstOrDefault(v => v.Id == new ObjectIdentifier("1.3.6.1.6.3.1.1.4.1.0"));

                                if (trapOidVar != null)
                                {
                                    trapOID = trapOidVar?.Data?.ToString() ?? "0.0";
                                }
                                else
                                {
                                    trapOID = message2.Enterprise.ToString();
                                }
                            }

                            deviceTime = pdu2.TimeStamp;
                        }

                        break;
                }

                var serverTime = DateTime.Now;

                if (Configuration.IsDatabaseUsingUTCTime)
                    serverTime = DateTime.UtcNow;

                ctx.Messages.Add(new SnmpMessageEntity()
                {
                    ServerDateTime = serverTime,
                    DeviceUpTime = deviceTime,
                    Id = Guid.CreateVersion7(),
                    SourceIp = msg.Sender.Address.ToString(),
                    TrapOid = trapOID,
                    Variables = variableString.ToString()
                });
            }

            await ctx.SaveChangesAsync();
        }
    }
}