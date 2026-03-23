using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetworkAnalyzer.Models;

namespace NetworkAnalyzer.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{

    [ObservableProperty]
    private ObservableCollection<NetworkInterfaceInfo> _networkInterfaces = new();

    [ObservableProperty]
    private NetworkInterfaceInfo? _selectedInterface;

    [ObservableProperty]
    private string _interfaceDetails = string.Empty;


    [ObservableProperty]
    private string _urlInput = "https://www.example.com:443/path/page?key=value&foo=bar#section1";

    [ObservableProperty]
    private string _urlParseResult = string.Empty;

    [ObservableProperty]
    private string _pingResult = string.Empty;

    [ObservableProperty]
    private string _dnsResult = string.Empty;

    [ObservableProperty]
    private string _addressTypeResult = string.Empty;


    [ObservableProperty]
    private ObservableCollection<UrlHistoryItem> _urlHistory = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = "Готово";



    public MainWindowViewModel()
    {
        LoadNetworkInterfaces();
    }


    [RelayCommand]
    private void LoadNetworkInterfaces()
    {
        NetworkInterfaces.Clear();
        StatusMessage = "Загрузка сетевых интерфейсов...";

        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();

            foreach (var ni in interfaces)
            {
                var info = new NetworkInterfaceInfo
                {
                    Name = ni.Name,
                    Description = ni.Description,
                    InterfaceType = ni.NetworkInterfaceType.ToString(),
                    Status = ni.OperationalStatus.ToString(),
                    Speed = FormatSpeed(ni.Speed),
                    MacAddress = FormatMacAddress(ni.GetPhysicalAddress())
                };

                try
                {
                    var ipProps = ni.GetIPProperties();

                    foreach (var addr in ipProps.UnicastAddresses)
                    {
                        info.IpAddresses.Add(
                            $"{addr.Address} ({addr.Address.AddressFamily})");

                        if (addr.IPv4Mask != null)
                        {
                            info.SubnetMasks.Add(addr.IPv4Mask.ToString());
                        }
                    }


                    foreach (var dns in ipProps.DnsAddresses)
                    {
                        info.DnsAddresses.Add(dns.ToString());
                    }

                    var gateway = ipProps.GatewayAddresses.FirstOrDefault();
                    if (gateway != null)
                    {
                        info.GatewayAddress = gateway.Address.ToString();
                    }
                }
                catch
                {
                }

                NetworkInterfaces.Add(info);
            }

            StatusMessage = $"Найдено {NetworkInterfaces.Count} интерфейс(ов)";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка: {ex.Message}";
        }
    }


    partial void OnSelectedInterfaceChanged(NetworkInterfaceInfo? value)
    {
        if (value == null)
        {
            InterfaceDetails = string.Empty;
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"══════════════════════════════════════════");
        sb.AppendLine($"  Название:       {value.Name}");
        sb.AppendLine($"  Описание:       {value.Description}");
        sb.AppendLine($"  Тип:            {value.InterfaceType}");
        sb.AppendLine($"  Статус:         {value.Status}");
        sb.AppendLine($"  MAC-адрес:      {value.MacAddress}");
        sb.AppendLine($"  Скорость:       {value.Speed}");
        sb.AppendLine($"═══════════════════════════════════════════");

        if (value.IpAddresses.Any())
        {
            sb.AppendLine($"  IP-адреса:");
            for (int i = 0; i < value.IpAddresses.Count; i++)
            {
                sb.AppendLine($"    • {value.IpAddresses[i]}");
                if (i < value.SubnetMasks.Count && value.SubnetMasks[i] != "0.0.0.0")
                {
                    sb.AppendLine($"      Маска: {value.SubnetMasks[i]}");
                }
            }
        }

        if (!string.IsNullOrEmpty(value.GatewayAddress))
        {
            sb.AppendLine($"  Шлюз:           {value.GatewayAddress}");
        }

        if (value.DnsAddresses.Any())
        {
            sb.AppendLine($"  DNS-серверы:");
            foreach (var dns in value.DnsAddresses)
            {
                sb.AppendLine($"    • {dns}");
            }
        }

        sb.AppendLine($"═══════════════════════════════════════════");
        InterfaceDetails = sb.ToString();
    }


    [RelayCommand]
    private void ParseUrl()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            UrlParseResult = "Введите URL для анализа.";
            return;
        }

        try
        {
            string input = UrlInput.Trim();

            if (!input.Contains("://"))
            {
                input = "http://" + input;
            }

            var uri = new Uri(input);

            var sb = new StringBuilder();
            sb.AppendLine("╔════════════════════════════════════════╗");
            sb.AppendLine("║        РЕЗУЛЬТАТ ПАРСИНГА URL          ║");
            sb.AppendLine("╠════════════════════════════════════════╣");
            sb.AppendLine($"  Полный URL:        {uri.AbsoluteUri}");
            sb.AppendLine($"  Схема (протокол):  {uri.Scheme}");
            sb.AppendLine($"  Хост:              {uri.Host}");
            sb.AppendLine($"  Порт:              {uri.Port}");
            sb.AppendLine($"  Путь:              {uri.AbsolutePath}");
            sb.AppendLine($"  Параметры запроса:  {(string.IsNullOrEmpty(uri.Query) ? "(нет)" : uri.Query)}");
            sb.AppendLine($"  Фрагмент:          {(string.IsNullOrEmpty(uri.Fragment) ? "(нет)" : uri.Fragment)}");
            sb.AppendLine($"  UserInfo:          {(string.IsNullOrEmpty(uri.UserInfo) ? "(нет)" : uri.UserInfo)}");
            sb.AppendLine($"  IsDefaultPort:     {uri.IsDefaultPort}");
            sb.AppendLine($"  IsLoopback:        {uri.IsLoopback}");
            sb.AppendLine("╚════════════════════════════════════════╝");


            if (!string.IsNullOrEmpty(uri.Query))
            {
                sb.AppendLine();
                sb.AppendLine("  Параметры запроса (детально):");
                var queryParams = uri.Query.TrimStart('?').Split('&');
                foreach (var param in queryParams)
                {
                    var parts = param.Split('=', 2);
                    string key = Uri.UnescapeDataString(parts[0]);
                    string val = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "(пусто)";
                    sb.AppendLine($"    • {key} = {val}");
                }
            }

            UrlParseResult = sb.ToString();
        }
        catch (UriFormatException ex)
        {
            UrlParseResult = $"❌ Некорректный URL: {ex.Message}";
        }
        catch (Exception ex)
        {
            UrlParseResult = $"❌ Ошибка: {ex.Message}";
        }
    }


    [RelayCommand]
    private async Task PingHostAsync()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            PingResult = "Введите URL или хост.";
            return;
        }

        IsLoading = true;
        StatusMessage = "Выполняется ping...";

        try
        {
            string host = ExtractHost(UrlInput.Trim());
            PingResult = $"Ping {host}...\n";

            using var ping = new Ping();
            var sb = new StringBuilder();
            sb.AppendLine($"Ping хоста: {host}");
            sb.AppendLine(new string('─', 40));

            long totalTime = 0;
            int successCount = 0;

            for (int i = 0; i < 4; i++)
            {
                try
                {
                    var reply = await ping.SendPingAsync(host, 3000);

                    if (reply.Status == IPStatus.Success)
                    {
                        sb.AppendLine(
                            $"  ✅ Ответ от {reply.Address}: " +
                            $"время={reply.RoundtripTime}мс TTL={reply.Options?.Ttl ?? 0}");
                        totalTime += reply.RoundtripTime;
                        successCount++;
                    }
                    else
                    {
                        sb.AppendLine($"  ❌ {reply.Status}");
                    }
                }
                catch (Exception ex)
                {
                    sb.AppendLine($"  ❌ Ошибка: {ex.Message}");
                }

                await Task.Delay(500);
            }

            sb.AppendLine(new string('─', 40));
            sb.AppendLine($"  Отправлено: 4, Получено: {successCount}, " +
                          $"Потеряно: {4 - successCount}");
            if (successCount > 0)
            {
                sb.AppendLine($"  Среднее время: {totalTime / successCount}мс");
            }

            PingResult = sb.ToString();

            AddToHistory(UrlInput.Trim(), host,
                successCount > 0, successCount > 0 ? totalTime / successCount : 0);

            StatusMessage = "Ping завершён";
        }
        catch (Exception ex)
        {
            PingResult = $"❌ Ошибка: {ex.Message}";
            StatusMessage = "Ошибка ping";
        }
        finally
        {
            IsLoading = false;
        }
    }


    [RelayCommand]
    private async Task ResolveDnsAsync()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            DnsResult = "Введите URL или хост.";
            return;
        }

        IsLoading = true;
        StatusMessage = "Получение DNS-информации...";

        try
        {
            string host = ExtractHost(UrlInput.Trim());

            var sb = new StringBuilder();
            sb.AppendLine($"DNS-информация для: {host}");
            sb.AppendLine(new string('─', 40));

            try
            {
                var hostEntry = await Dns.GetHostEntryAsync(host);

                sb.AppendLine($"  Имя хоста:  {hostEntry.HostName}");

                if (hostEntry.Aliases.Any())
                {
                    sb.AppendLine($"  Алиасы:");
                    foreach (var alias in hostEntry.Aliases)
                    {
                        sb.AppendLine($"    • {alias}");
                    }
                }

                sb.AppendLine($"  IP-адреса:");
                foreach (var addr in hostEntry.AddressList)
                {
                    string family = addr.AddressFamily == AddressFamily.InterNetworkV6
                        ? "IPv6" : "IPv4";
                    string addrType = DetermineAddressType(addr);
                    sb.AppendLine($"    • {addr} ({family}) [{addrType}]");
                }
            }
            catch (SocketException ex)
            {
                sb.AppendLine($"  ❌ Не удалось разрешить: {ex.Message}");
            }

            DnsResult = sb.ToString();
            StatusMessage = "DNS-запрос выполнен";
        }
        catch (Exception ex)
        {
            DnsResult = $"❌ Ошибка: {ex.Message}";
            StatusMessage = "Ошибка DNS";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task CheckAddressTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            AddressTypeResult = "Введите URL или хост.";
            return;
        }

        IsLoading = true;

        try
        {
            string host = ExtractHost(UrlInput.Trim());

            var sb = new StringBuilder();
            sb.AppendLine($"Анализ типа адреса: {host}");
            sb.AppendLine(new string('─', 40));

            if (IPAddress.TryParse(host, out var ipAddr))
            {
                string type = DetermineAddressType(ipAddr);
                sb.AppendLine($"  Адрес:  {ipAddr}");
                sb.AppendLine($"  Тип:    {type}");
                sb.AppendLine($"  Семейство: {ipAddr.AddressFamily}");
            }
            else
            {

                try
                {
                    var addresses = await Dns.GetHostAddressesAsync(host);
                    foreach (var addr in addresses)
                    {
                        string type = DetermineAddressType(addr);
                        sb.AppendLine($"  {addr} → {type}");
                    }
                }
                catch (SocketException)
                {
                    sb.AppendLine($"  ❌ Не удалось р��зрешить хост");
                }
            }

            AddressTypeResult = sb.ToString();
        }
        catch (Exception ex)
        {
            AddressTypeResult = $"❌ Ошибка: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }


    [RelayCommand]
    private void ClearHistory()
    {
        UrlHistory.Clear();
        StatusMessage = "История очищена";
    }

    private string ExtractHost(string input)
    {
        try
        {
            if (!input.Contains("://"))
                input = "http://" + input;
            return new Uri(input).Host;
        }
        catch
        {
            return input;
        }
    }

    private static string FormatMacAddress(PhysicalAddress address)
    {
        var bytes = address.GetAddressBytes();
        if (bytes.Length == 0) return "Н/Д";
        return string.Join(":", bytes.Select(b => b.ToString("X2")));
    }

    private static string FormatSpeed(long speedBps)
    {
        if (speedBps <= 0) return "Н/Д";
        if (speedBps >= 1_000_000_000) return $"{speedBps / 1_000_000_000.0:F1} Гбит/с";
        if (speedBps >= 1_000_000) return $"{speedBps / 1_000_000.0:F1} Мбит/с";
        if (speedBps >= 1_000) return $"{speedBps / 1_000.0:F1} Кбит/с";
        return $"{speedBps} бит/с";
    }

    private static string DetermineAddressType(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
            return "🔁 Loopback";

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal) return "🔗 Link-Local (IPv6)";
            if (address.IsIPv6SiteLocal) return "🏠 Site-Local (IPv6)";
            if (address.IsIPv6Multicast) return "📡 Multicast (IPv6)";
            return "🌐 Публичный (IPv6)";
        }

        // IPv4
        var bytes = address.GetAddressBytes();
        if (bytes[0] == 10) return "🏠 Локальный (10.x.x.x)";
        if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            return "🏠 Локальный (172.16-31.x.x)";
        if (bytes[0] == 192 && bytes[1] == 168)
            return "🏠 Локальный (192.168.x.x)";
        if (bytes[0] == 169 && bytes[1] == 254)
            return "🔗 Link-Local (169.254.x.x)";
        if (bytes[0] >= 224 && bytes[0] <= 239)
            return "📡 Multicast";
        if (bytes[0] == 255)
            return "📢 Broadcast";

        return "🌐 Публичный";
    }

    private void AddToHistory(string url, string host, bool isReachable, long pingTime)
    {
        string addrType = "Неизвестно";
        try
        {
            if (IPAddress.TryParse(host, out var ip))
            {
                addrType = DetermineAddressType(ip);
            }
            else
            {
                var addrs = Dns.GetHostAddresses(host);
                if (addrs.Any())
                    addrType = DetermineAddressType(addrs.First());
            }
        }
        catch { }

        var item = new UrlHistoryItem
        {
            Timestamp = DateTime.Now,
            Url = url,
            Host = host,
            IsReachable = isReachable,
            PingTime = pingTime,
            AddressType = addrType
        };

        UrlHistory.Insert(0, item);

        while (UrlHistory.Count > 50)
        {
            UrlHistory.RemoveAt(UrlHistory.Count - 1);
        }
    }
}