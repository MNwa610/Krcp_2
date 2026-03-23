using System.Collections.Generic;

namespace NetworkAnalyzer.Models;

public class NetworkInterfaceInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string InterfaceType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public string Speed { get; set; } = string.Empty;
    public List<string> IpAddresses { get; set; } = new();
    public List<string> SubnetMasks { get; set; } = new();
    public List<string> DnsAddresses { get; set; } = new();
    public string GatewayAddress { get; set; } = string.Empty;

    public override string ToString() => $"{Name} ({Status})";
}