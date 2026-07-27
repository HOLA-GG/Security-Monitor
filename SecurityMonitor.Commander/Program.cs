using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SecurityMonitor.Commander.Services;
using System.Text;
using System.Text.Json;

var options = new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
};
var builder = WebApplication.CreateBuilder(options);

builder.Host.UseWindowsService();

// Configurar puerto dinámico para el Dashboard
var serverPort = builder.Configuration.GetValue<int>("AgentSettings:ServerPort", 5001);
builder.WebHost.UseUrls($"http://0.0.0.0:{serverPort}");

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddSingleton<SoldierRegistryService>();
builder.Services.AddHostedService<SecurityMonitor.Commander.Services.BroadcastService>();

var app = builder.Build();

app.MapControllers();

// Endpoint API para retornar soldados como JSON
app.MapGet("/api/soldiers", (SoldierRegistryService registry) =>
{
    return Results.Json(registry.GetAllSoldiers());
});

// Dashboard HTML Premium con Leaflet/OpenStreetMap y modal de Wishlist
app.MapGet("/", (SoldierRegistryService registry, IConfiguration config) =>
{
    var soldiers = registry.GetAllSoldiers();
    var authorizedNet = config.GetValue<string>("AgentSettings:AuthorizedNetwork") ?? "No configurada";
    var baseLat = config.GetValue<double>("AgentSettings:OriginLatitude", 4.60971);
    var baseLon = config.GetValue<double>("AgentSettings:OriginLongitude", -74.08175);
    var baseRadius = config.GetValue<double>("AgentSettings:AllowedRadiusMeters", 500);

    var sb = new StringBuilder();
    sb.AppendLine("<!DOCTYPE html>");
    sb.AppendLine("<html lang='es'>");
    sb.AppendLine("<head>");
    sb.AppendLine("  <meta charset='UTF-8'>");
    sb.AppendLine("  <title>Comandante Web - Centro de Control</title>");
    sb.AppendLine("  <link rel='stylesheet' href='https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.4.0/css/all.min.css'>");
    sb.AppendLine("  <link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css' />");
    sb.AppendLine("  <style>");
    sb.AppendLine("    :root {");
    sb.AppendLine("      --bg: #0f172a;");
    sb.AppendLine("      --card-bg: #1e293b;");
    sb.AppendLine("      --primary: #38bdf8;");
    sb.AppendLine("      --success: #22c55e;");
    sb.AppendLine("      --danger: #ef4444;");
    sb.AppendLine("      --warning: #f59e0b;");
    sb.AppendLine("      --offline: #64748b;");
    sb.AppendLine("      --text: #f8fafc;");
    sb.AppendLine("      --border: #334155;");
    sb.AppendLine("    }");
    sb.AppendLine("    * { box-sizing: border-box; margin: 0; padding: 0; }");
    sb.AppendLine("    body {");
    sb.AppendLine("      font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;");
    sb.AppendLine("      background-color: var(--bg);");
    sb.AppendLine("      color: var(--text);");
    sb.AppendLine("      height: 100vh;");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      flex-direction: column;");
    sb.AppendLine("      overflow: hidden;");
    sb.AppendLine("    }");
    sb.AppendLine("    header {");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      justify-content: space-between;");
    sb.AppendLine("      align-items: center;");
    sb.AppendLine("      padding: 15px 30px;");
    sb.AppendLine("      background: #111827;");
    sb.AppendLine("      border-bottom: 1px solid var(--border);");
    sb.AppendLine("      height: 70px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .header-logo { font-size: 1.4em; font-weight: 800; letter-spacing: 0.5px; color: var(--primary); }");
    sb.AppendLine("    .header-logo span { color: var(--text); font-weight: 300; }");
    sb.AppendLine("    .header-info { display: flex; gap: 15px; align-items: center; }");
    sb.AppendLine("    .badge-info {");
    sb.AppendLine("      background: rgba(30, 41, 59, 0.7);");
    sb.AppendLine("      padding: 8px 16px;");
    sb.AppendLine("      border-radius: 8px;");
    sb.AppendLine("      border: 1px solid var(--border);");
    sb.AppendLine("      font-size: 0.9em;");
    sb.AppendLine("    }");
    sb.AppendLine("    .btn-action {");
    sb.AppendLine("      background: var(--primary);");
    sb.AppendLine("      color: #0f172a;");
    sb.AppendLine("      padding: 8px 16px;");
    sb.AppendLine("      border-radius: 8px;");
    sb.AppendLine("      border: none;");
    sb.AppendLine("      font-weight: 600;");
    sb.AppendLine("      cursor: pointer;");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      align-items: center;");
    sb.AppendLine("      gap: 8px;");
    sb.AppendLine("      transition: all 0.2s;");
    sb.AppendLine("    }");
    sb.AppendLine("    .btn-action:hover { background: #0ea5e9; }");
    sb.AppendLine("    .main-container {");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      flex: 1;");
    sb.AppendLine("      height: calc(100vh - 70px);");
    sb.AppendLine("      overflow: hidden;");
    sb.AppendLine("    }");
    sb.AppendLine("    .sidebar {");
    sb.AppendLine("      width: 380px;");
    sb.AppendLine("      background: #0b0f19;");
    sb.AppendLine("      border-right: 1px solid var(--border);");
    sb.AppendLine("      padding: 20px;");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      flex-direction: column;");
    sb.AppendLine("      gap: 15px;");
    sb.AppendLine("      overflow-y: auto;");
    sb.AppendLine("    }");
    sb.AppendLine("    .sidebar-title {");
    sb.AppendLine("      font-size: 1.1em;");
    sb.AppendLine("      font-weight: 700;");
    sb.AppendLine("      color: #94a3b8;");
    sb.AppendLine("      margin-bottom: 10px;");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      justify-content: space-between;");
    sb.AppendLine("      align-items: center;");
    sb.AppendLine("    }");
    sb.AppendLine("    .map-container {");
    sb.AppendLine("      flex: 1;");
    sb.AppendLine("      background: #111;");
    sb.AppendLine("      position: relative;");
    sb.AppendLine("    }");
    sb.AppendLine("    #map {");
    sb.AppendLine("      width: 100%;");
    sb.AppendLine("      height: 100%;");
    sb.AppendLine("    }");
    sb.AppendLine("    .card {");
    sb.AppendLine("      background: var(--card-bg);");
    sb.AppendLine("      border-radius: 12px;");
    sb.AppendLine("      padding: 16px;");
    sb.AppendLine("      border: 1px solid var(--border);");
    sb.AppendLine("      position: relative;");
    sb.AppendLine("      overflow: hidden;");
    sb.AppendLine("      cursor: pointer;");
    sb.AppendLine("      transition: all 0.2s ease-in-out;");
    sb.AppendLine("      margin-bottom: 10px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .card::before {");
    sb.AppendLine("      content: '';");
    sb.AppendLine("      position: absolute;");
    sb.AppendLine("      top: 0;");
    sb.AppendLine("      left: 0;");
    sb.AppendLine("      width: 4px;");
    sb.AppendLine("      height: 100%;");
    sb.AppendLine("      background: var(--offline);");
    sb.AppendLine("    }");
    sb.AppendLine("    .card.online::before { background: var(--success); }");
    sb.AppendLine("    .card.alert::before { background: var(--danger); }");
    sb.AppendLine("    .card.warning::before { background: var(--warning); }");
    sb.AppendLine("    .card.alert { animation: pulse-border 2s infinite; }");
    sb.AppendLine("    @keyframes pulse-border {");
    sb.AppendLine("      0%, 100% { border-color: var(--border); }");
    sb.AppendLine("      50% { border-color: var(--danger); }");
    sb.AppendLine("    }");
    sb.AppendLine("    .card:hover {");
    sb.AppendLine("      transform: translateY(-2px);");
    sb.AppendLine("      border-color: var(--primary);");
    sb.AppendLine("      box-shadow: 0 4px 12px rgba(0, 0, 0, 0.2);");
    sb.AppendLine("    }");
    sb.AppendLine("    .card-header {");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      justify-content: space-between;");
    sb.AppendLine("      align-items: flex-start;");
    sb.AppendLine("      margin-bottom: 12px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .card-title {");
    sb.AppendLine("      font-weight: 700;");
    sb.AppendLine("      font-size: 1.05em;");
    sb.AppendLine("    }");
    sb.AppendLine("    .card-user {");
    sb.AppendLine("      font-size: 0.85em;");
    sb.AppendLine("      color: #94a3b8;");
    sb.AppendLine("      margin-top: 2px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .status-badge {");
    sb.AppendLine("      padding: 3px 8px;");
    sb.AppendLine("      border-radius: 9999px;");
    sb.AppendLine("      font-size: 0.7em;");
    sb.AppendLine("      font-weight: 800;");
    sb.AppendLine("      text-transform: uppercase;");
    sb.AppendLine("    }");
    sb.AppendLine("    .card.online .status-badge { background: rgba(34, 197, 94, 0.15); color: var(--success); }");
    sb.AppendLine("    .card.alert .status-badge { background: rgba(239, 68, 68, 0.15); color: var(--danger); }");
    sb.AppendLine("    .card.warning .status-badge { background: rgba(245, 158, 11, 0.15); color: var(--warning); }");
    sb.AppendLine("    .card.offline .status-badge { background: rgba(100, 116, 139, 0.15); color: var(--offline); }");
    sb.AppendLine("    .card-details {");
    sb.AppendLine("      font-size: 0.8em;");
    sb.AppendLine("      color: #cbd5e1;");
    sb.AppendLine("      display: flex;");
    sb.AppendLine("      flex-direction: column;");
    sb.AppendLine("      gap: 6px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .detail-row { display: flex; align-items: center; gap: 8px; }");
    sb.AppendLine("    .detail-row i { color: var(--primary); width: 14px; }");
    sb.AppendLine("    .no-soldiers {");
    sb.AppendLine("      text-align: center;");
    sb.AppendLine("      padding: 40px 20px;");
    sb.AppendLine("      color: #64748b;");
    sb.AppendLine("      border: 1px dashed var(--border);");
    sb.AppendLine("      border-radius: 12px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .no-soldiers i { font-size: 2.5em; margin-bottom: 10px; }");
    sb.AppendLine("    .modal {");
    sb.AppendLine("      display: none; position: fixed; z-index: 9999; left: 0; top: 0; width: 100%; height: 100%;");
    sb.AppendLine("      background: rgba(10, 14, 23, 0.85); backdrop-filter: blur(6px); justify-content: center; align-items: center;");
    sb.AppendLine("    }");
    sb.AppendLine("    .modal-content {");
    sb.AppendLine("      background: #1e293b; border: 1px solid var(--border); border-radius: 16px; width: 650px;");
    sb.AppendLine("      max-width: 95%; max-height: 85%; display: flex; flex-direction: column; overflow: hidden;");
    sb.AppendLine("      box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.5);");
    sb.AppendLine("    }");
    sb.AppendLine("    .modal-header {");
    sb.AppendLine("      padding: 20px; border-bottom: 1px solid var(--border); display: flex; justify-content: space-between; align-items: center;");
    sb.AppendLine("    }");
    sb.AppendLine("    .modal-body {");
    sb.AppendLine("      padding: 24px; overflow-y: auto; color: var(--text); font-size: 0.95em; display: flex; flex-direction: column; gap: 20px;");
    sb.AppendLine("    }");
    sb.AppendLine("    .wishlist-cat { margin-bottom: 15px; }");
    sb.AppendLine("    .wishlist-cat h4 { color: #cbd5e1; border-bottom: 1px solid var(--border); padding-bottom: 6px; margin-bottom: 10px; font-size: 1.1em; display: flex; align-items: center; gap: 8px; }");
    sb.AppendLine("    .wishlist-list { list-style: none; padding-left: 5px; display: flex; flex-direction: column; gap: 8px; }");
    sb.AppendLine("    .wishlist-item { display: flex; align-items: start; gap: 10px; }");
    sb.AppendLine("    .wishlist-item i { margin-top: 3px; }");
    sb.AppendLine("    .status-done { background: rgba(34, 197, 94, 0.1); color: var(--success); padding: 1px 6px; border-radius: 4px; font-size: 0.8em; margin-left: 5px; font-weight: 600; }");
    sb.AppendLine("  </style>");
    sb.AppendLine("</head>");
    sb.AppendLine("<body>");
    sb.AppendLine("  <header>");
    sb.AppendLine("    <div class='header-logo'>SECURITY <span>MONITOR</span> <small style='font-size:0.5em; vertical-align:middle; color:var(--primary); border: 1px solid var(--primary); padding: 2px 6px; border-radius: 4px; margin-left: 5px;'>WEB</small></div>");
    sb.AppendLine("    <div class='header-info'>");
    sb.AppendLine($"      <button class='badge-info' style='cursor:pointer; color:var(--primary); font-weight:600;' onclick='openWishlist()'><i class='fas fa-list-check'></i> Wishlist & Roadmap</button>");
    sb.AppendLine($"      <div class='badge-info'><i class='fas fa-network-wired'></i> Redes: <strong style='color:var(--success)'>{authorizedNet}</strong></div>");
    sb.AppendLine($"      <div class='badge-info'><i class='fas fa-shield-halved'></i> Agentes: <strong id='agent-count'>0</strong></div>");
    sb.AppendLine("      <a href='/settings' class='btn-action'><i class='fas fa-cog'></i> Configuración</a>");
    sb.AppendLine("    </div>");
    sb.AppendLine("  </header>");
    sb.AppendLine("  <div class='main-container'>");
    sb.AppendLine("    <div class='sidebar'>");
    sb.AppendLine("      <div class='sidebar-title'>");
    sb.AppendLine("        <span>Dispositivos Soldados</span>");
    sb.AppendLine("        <span id='sync-indicator' style='font-size:0.8em; font-weight:normal; color:#64748b;'><i class='fas fa-rotate fa-spin'></i></span>");
    sb.AppendLine("      </div>");
    sb.AppendLine("      <div id='soldiers-list'></div>");
    sb.AppendLine("    </div>");
    sb.AppendLine("    <div class='map-container'>");
    sb.AppendLine("      <div id='map'></div>");
    sb.AppendLine("    </div>");
    sb.AppendLine("  </div>");
    sb.AppendLine("  ");
    sb.AppendLine("  <!-- Modal de Wishlist -->");
    sb.AppendLine("  <div id='wishlist-modal' class='modal'>");
    sb.AppendLine("    <div class='modal-content'>");
    sb.AppendLine("      <div class='modal-header'>");
    sb.AppendLine("        <h3 style='color:var(--primary); font-weight:700;'><i class='fas fa-list-check'></i> Wishlist & Futuro (Roadmap)</h3>");
    sb.AppendLine("        <span onclick='closeWishlist()' style='cursor:pointer; color:#94a3b8; font-size:1.5em; font-weight:bold;'>&times;</span>");
    sb.AppendLine("      </div>");
    sb.AppendLine("      <div class='modal-body'>");

    // Geolocalización
    sb.AppendLine("        <div class='wishlist-cat'>");
    sb.AppendLine("          <h4><i class='fas fa-map-location-dot' style='color:var(--primary);'></i> Geolocalización y Precisión</h4>");
    sb.AppendLine("          <ul class='wishlist-list'>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Múltiples Zonas Seguras:</strong> Permitir múltiples ubicaciones permitidas.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Triangulación por Wi-Fi:</strong> Escaneo de BSSID para geolocalización precisa.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Reset Remoto:</strong> Ordenar al soldado borrar y recapturar sede base.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Log de Proveedor:</strong> Registrar si se usó GPS o triangulación IP.</div></li>");
    sb.AppendLine("          </ul>");
    sb.AppendLine("        </div>");

    // Seguridad
    sb.AppendLine("        <div class='wishlist-cat'>");
    sb.AppendLine("          <h4><i class='fas fa-shield-halved' style='color:var(--success);'></i> Seguridad y Robustez</h4>");
    sb.AppendLine("          <ul class='wishlist-list'>");
    sb.AppendLine("            <li class='wishlist-item'><i class='fas fa-square-check' style='color:var(--success);'></i> <div><strong>Configuración Encriptada:</strong> Cifrado AES-256 local. <span class='status-done'>Completado</span></div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='fas fa-square-check' style='color:var(--success);'></i> <div><strong>Identidad por Hardware:</strong> HWID único basado en BIOS + MAC. <span class='status-done'>Completado</span></div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='fas fa-square-check' style='color:var(--success);'></i> <div><strong>Tráfico Encriptado:</strong> AES-256 + HMAC-SHA256. <span class='status-done'>Completado</span></div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Modo Servicio Robusto:</strong> Watchdog para auto-reinicio del agente.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Detección de Manipulación:</strong> Alerta si se altera el JSON externamente.</div></li>");
    sb.AppendLine("          </ul>");
    sb.AppendLine("        </div>");

    // Dashboard
    sb.AppendLine("        <div class='wishlist-cat'>");
    sb.AppendLine("          <h4><i class='fas fa-chart-line' style='color:var(--primary);'></i> Dashboard y Monitoreo</h4>");
    sb.AppendLine("          <ul class='wishlist-list'>");
    sb.AppendLine("            <li class='wishlist-item'><i class='fas fa-square-check' style='color:var(--success);'></i> <div><strong>Mapa Interactivo:</strong> OpenStreetMap y Leaflet en tiempo real. <span class='status-done'>Completado</span></div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Alertas en Tiempo Real:</strong> SignalR / WebSockets en lugar de polling.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Notificaciones Externas:</strong> Alertas vía Telegram, Email o WhatsApp.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Histórico de Ubicaciones:</strong> Registro de migas de pan (breadcrumbs).</div></li>");
    sb.AppendLine("          </ul>");
    sb.AppendLine("        </div>");

    // Admin
    sb.AppendLine("        <div class='wishlist-cat'>");
    sb.AppendLine("          <h4><i class='fas fa-sliders' style='color:var(--warning);'></i> Administración y Control</h4>");
    sb.AppendLine("          <ul class='wishlist-list'>");
    sb.AppendLine("            <li class='wishlist-item'><i class='fas fa-square-check' style='color:var(--success);'></i> <div><strong>Configuración Centralizada:</strong> Descarga dinámica de SSID y geocerca. <span class='status-done'>Completado</span></div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Comandos Remotos:</strong> Capturas, avisos, y bloqueo preventivo.</div></li>");
    sb.AppendLine("            <li class='wishlist-item'><i class='far fa-square' style='color:#64748b;'></i> <div><strong>Auto-Update:</strong> Auto-actualización dinámica.</div></li>");
    sb.AppendLine("          </ul>");
    sb.AppendLine("        </div>");

    sb.AppendLine("      </div>");
    sb.AppendLine("    </div>");
    sb.AppendLine("  </div>");

    sb.AppendLine("  <script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>");
    sb.AppendLine("  <script>");
    sb.AppendLine($"    const baseConfig = {{");
    sb.AppendLine($"      lat: {baseLat.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    sb.AppendLine($"      lon: {baseLon.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    sb.AppendLine($"      radius: {baseRadius.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    sb.AppendLine($"      authorizedSsid: '{authorizedNet}'");
    sb.AppendLine($"    }};");
    sb.AppendLine("    ");
    sb.AppendLine("    // Inicializar mapa Leaflet");
    sb.AppendLine("    const map = L.map('map').setView([baseConfig.lat, baseConfig.lon], 15);");
    sb.AppendLine("    ");
    sb.AppendLine("    // Usar mapa oscuro CartoDB");
    sb.AppendLine("    L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {");
    sb.AppendLine("      attribution: '&copy; OpenStreetMap contributors &copy; CARTO'");
    sb.AppendLine("    }).addTo(map);");
    sb.AppendLine("    ");
    sb.AppendLine("    // Dibujar geocerca");
    sb.AppendLine("    const geofenceCircle = L.circle([baseConfig.lat, baseConfig.lon], {");
    sb.AppendLine("      color: '#38bdf8',");
    sb.AppendLine("      fillColor: '#38bdf8',");
    sb.AppendLine("      fillOpacity: 0.1,");
    sb.AppendLine("      weight: 1.5,");
    sb.AppendLine("      radius: baseConfig.radius");
    sb.AppendLine("    }).addTo(map);");
    sb.AppendLine("    ");
    sb.AppendLine("    // Marcador de base");
    sb.AppendLine("    const baseMarker = L.marker([baseConfig.lat, baseConfig.lon], {");
    sb.AppendLine("      icon: L.divIcon({");
    sb.AppendLine("        className: 'base-marker-icon',");
    sb.AppendLine("        html: '<div style=\"background:#38bdf8; width:12px; height:12px; border-radius:50%; border:2px solid #fff; box-shadow:0 0 10px #38bdf8;\"></div>',");
    sb.AppendLine("        iconSize: [12, 12]");
    sb.AppendLine("      })");
    sb.AppendLine("    }).addTo(map).bindPopup('<b>Centro de Geocerca (Sede Base)</b>');");
    sb.AppendLine("    ");
    sb.AppendLine("    const markers = {};");
    sb.AppendLine("    ");
    sb.AppendLine("    async function fetchSoldiers() {");
    sb.AppendLine("      const syncEl = document.getElementById('sync-indicator');");
    sb.AppendLine("      syncEl.style.opacity = '1';");
    sb.AppendLine("      try {");
    sb.AppendLine("        const response = await fetch('/api/soldiers');");
    sb.AppendLine("        const soldiers = await response.json();");
    sb.AppendLine("        ");
    sb.AppendLine("        document.getElementById('agent-count').innerText = soldiers.length;");
    sb.AppendLine("        const listContainer = document.getElementById('soldiers-list');");
    sb.AppendLine("        listContainer.innerHTML = '';");
    sb.AppendLine("        ");
    sb.AppendLine("        if (soldiers.length === 0) {");
    sb.AppendLine("          listContainer.innerHTML = `");
    sb.AppendLine("            <div class='no-soldiers'>");
    sb.AppendLine("              <i class='fas fa-laptop-code'></i>");
    sb.AppendLine("              <div>Esperando conexión de soldados...</div>");
    sb.AppendLine("            </div>`;");
    sb.AppendLine("          // Remover marcadores antiguos");
    sb.AppendLine("          for (let key in markers) {");
    sb.AppendLine("            map.removeLayer(markers[key]);");
    sb.AppendLine("            delete markers[key];");
    sb.AppendLine("          }");
    sb.AppendLine("          return;");
    sb.AppendLine("        }");
    sb.AppendLine("        ");
    sb.AppendLine("        const activeKeys = {};");
    sb.AppendLine("        ");
    sb.AppendLine("        soldiers.forEach(s => {");
    sb.AppendLine("          activeKeys[s.machineName] = true;");
    sb.AppendLine("          const lastSeenDate = new Date(s.lastSeen);");
    sb.AppendLine("          const diffMs = new Date() - lastSeenDate;");
    sb.AppendLine("          const diffMin = diffMs / 1000 / 60;");
    sb.AppendLine("          ");
    sb.AppendLine("          const isCriticalOffline = diffMin >= 30;");
    sb.AppendLine("          const isOffline = diffMin >= 5 && !isCriticalOffline;");
    sb.AppendLine("          const hasAlert = !s.isOnAuthorizedNetwork || !s.isInAllowedRadius || isCriticalOffline;");
    sb.AppendLine("          ");
    sb.AppendLine("          let statusClass = 'online';");
    sb.AppendLine("          let statusText = 'Protegido';");
    sb.AppendLine("          let markerColor = '#22c55e'; // verde");
    sb.AppendLine("          ");
    sb.AppendLine("          if (hasAlert) {");
    sb.AppendLine("            statusClass = 'alert';");
    sb.AppendLine("            statusText = isCriticalOffline ? 'PERDIDO (>30m)' : 'ALERTA';");
    sb.AppendLine("            markerColor = '#ef4444'; // rojo");
    sb.AppendLine("          } else if (isOffline) {");
    sb.AppendLine("            statusClass = 'warning';");
    sb.AppendLine("            statusText = 'Apagado / Sin Red';");
    sb.AppendLine("            markerColor = '#f59e0b'; // naranja");
    sb.AppendLine("          }");
    sb.AppendLine("          ");
    sb.AppendLine("          // Crear tarjeta");
    sb.AppendLine("          const card = document.createElement('div');");
    sb.AppendLine("          card.className = `card ${statusClass}`;");
    sb.AppendLine("          card.innerHTML = `");
    sb.AppendLine("            <div class='card-header'>");
    sb.AppendLine("              <div>");
    sb.AppendLine("                <div class='card-title'>\\${s.machineName}</div>");
    sb.AppendLine("                <div class='card-user'><i class='fas fa-user'></i> \\${s.userName}</div>");
    sb.AppendLine("              </div>");
    sb.AppendLine("              <span class='status-badge'>\\${statusText}</span>");
    sb.AppendLine("            </div>");
    sb.AppendLine("            <div class='card-details'>");
    sb.AppendLine("              <div class='detail-row'><i class='fas fa-plug'></i> IP: \\${s.ipAddress}</div>");
    sb.AppendLine("              <div class='detail-row'><i class='fas fa-wifi'></i> Red: \\${s.currentNetworkSsid || 'N/A'} (\\${s.connectionType})</div>");
    sb.AppendLine("              <div class='detail-row'><i class='fas fa-clock'></i> Pulso: \\${diffMin < 1 ? 'ahora mismo' : 'hace ' + Math.round(diffMin) + 'm'}</div>");
    sb.AppendLine("            </div>`;");
    sb.AppendLine("          ");
    sb.AppendLine("          card.onclick = () => {");
    sb.AppendLine("            if (s.latitude && s.longitude) {");
    sb.AppendLine("              map.setView([s.latitude, s.longitude], 16);");
    sb.AppendLine("              if (markers[s.machineName]) {");
    sb.AppendLine("                markers[s.machineName].openPopup();");
    sb.AppendLine("              }");
    sb.AppendLine("            }");
    sb.AppendLine("          };");
    sb.AppendLine("          ");
    sb.AppendLine("          listContainer.appendChild(card);");
    sb.AppendLine("          ");
    sb.AppendLine("          // Actualizar/Crear marcador de Leaflet");
    sb.AppendLine("          if (s.latitude && s.longitude) {");
    sb.AppendLine("            const popupContent = `");
    sb.AppendLine("              <div style='color:#1e293b; font-family:sans-serif;'>");
    sb.AppendLine("                <b style='font-size:1.1em;'>\\${s.machineName}</b><br/>");
    sb.AppendLine("                <b>Usuario:</b> \\${s.userName}<br/>");
    sb.AppendLine("                <b>IP:</b> \\${s.ipAddress}<br/>");
    sb.AppendLine("                <b>Red:</b> \\${s.currentNetworkSsid} (\\${s.connectionType})<br/>");
    sb.AppendLine("                <b>Lat/Lon:</b> \\${s.latitude.toFixed(5)}, \\${s.longitude.toFixed(5)}<br/>");
    sb.AppendLine("                <b>Estado:</b> <span style='color:\\${markerColor}; font-weight:bold;'>\\${statusText}</span>");
    sb.AppendLine("              </div>`;");
    sb.AppendLine("            ");
    sb.AppendLine("            if (markers[s.machineName]) {");
    sb.AppendLine("              markers[s.machineName].setLatLng([s.latitude, s.longitude]);");
    sb.AppendLine("              markers[s.machineName].getPopup().setContent(popupContent);");
    sb.AppendLine("            } else {");
    sb.AppendLine("              markers[s.machineName] = L.marker([s.latitude, s.longitude], {");
    sb.AppendLine("                icon: L.divIcon({");
    sb.AppendLine("                  className: 'soldier-marker',");
    sb.AppendLine("                  html: \\`<div style=\"background:\\${markerColor}; width:16px; height:16px; border-radius:50%; border:3px solid #fff; box-shadow:0 0 8px rgba(0,0,0,0.5);\"></div>\\`,");
    sb.AppendLine("                  iconSize: [16, 16]");
    sb.AppendLine("                })");
    sb.AppendLine("              }).addTo(map).bindPopup(popupContent);");
    sb.AppendLine("            }");
    sb.AppendLine("          }");
    sb.AppendLine("        });");
    sb.AppendLine("        ");
    sb.AppendLine("        // Eliminar marcadores de soldados que ya no están");
    sb.AppendLine("        for (let key in markers) {");
    sb.AppendLine("          if (!activeKeys[key]) {");
    sb.AppendLine("            map.removeLayer(markers[key]);");
    sb.AppendLine("            delete markers[key];");
    sb.AppendLine("          }");
    sb.AppendLine("        }");
    sb.AppendLine("      } catch (err) {");
    sb.AppendLine("        console.error('Error al actualizar soldados:', err);");
    sb.AppendLine("      } finally {");
    sb.AppendLine("        setTimeout(() => { syncEl.style.opacity = '0'; }, 500);");
    sb.AppendLine("      }");
    sb.AppendLine("    }");
    sb.AppendLine("    ");
    sb.AppendLine("    function openWishlist() {");
    sb.AppendLine("      const modal = document.getElementById('wishlist-modal');");
    sb.AppendLine("      modal.style.display = 'flex';");
    sb.AppendLine("    }");
    sb.AppendLine("    ");
    sb.AppendLine("    function closeWishlist() {");
    sb.AppendLine("      const modal = document.getElementById('wishlist-modal');");
    sb.AppendLine("      modal.style.display = 'none';");
    sb.AppendLine("    }");
    sb.AppendLine("    ");
    sb.AppendLine("    // Cargar inicialmente y configurar temporizador");
    sb.AppendLine("    fetchSoldiers();");
    sb.AppendLine("    setInterval(fetchSoldiers, 5000);");
    sb.AppendLine("  </script>");
    sb.AppendLine("</body>");
    sb.AppendLine("</html>");
    return Results.Content(sb.ToString(), "text/html", Encoding.UTF8);
});


// Fase 2: Panel de Configuración Funcional
app.MapGet("/settings", (IConfiguration config, HttpContext context) =>
{
    var authorizedNet = config.GetValue<string>("AgentSettings:AuthorizedNetwork") ?? "";
    var baseLat = config.GetValue<double>("AgentSettings:OriginLatitude", 4.60971);
    var baseLon = config.GetValue<double>("AgentSettings:OriginLongitude", -74.08175);
    var baseRadius = config.GetValue<double>("AgentSettings:AllowedRadiusMeters", 500);
    var hasSaved = context.Request.Query.ContainsKey("saved") ? "true" : "false";

    var sb = new StringBuilder();
    sb.AppendLine("<!DOCTYPE html><html lang='es'><head><meta charset='UTF-8'><title>Configuración - Comandante Web</title>");
    sb.AppendLine("<link rel='stylesheet' href='https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.4.0/css/all.min.css'>");
    sb.AppendLine("<style>");
    sb.AppendLine("  :root {");
    sb.AppendLine("    --bg: #0f172a;");
    sb.AppendLine("    --card-bg: #1e293b;");
    sb.AppendLine("    --primary: #38bdf8;");
    sb.AppendLine("    --success: #22c55e;");
    sb.AppendLine("    --text: #f8fafc;");
    sb.AppendLine("    --border: #334155;");
    sb.AppendLine("  }");
    sb.AppendLine("  body { font-family: 'Segoe UI', sans-serif; background: var(--bg); color: var(--text); padding: 40px; }");
    sb.AppendLine("  .container { background: var(--card-bg); padding: 30px; border-radius: 12px; border: 1px solid var(--border); max-width: 600px; margin: 0 auto; }");
    sb.AppendLine("  h2 { border-bottom: 2px solid var(--primary); padding-bottom: 10px; color: var(--primary); margin-bottom: 20px; }");
    sb.AppendLine("  .form-group { margin-bottom: 20px; }");
    sb.AppendLine("  label { display: block; font-weight: bold; margin-bottom: 8px; color: #cbd5e1; }");
    sb.AppendLine("  input { width: 100%; padding: 10px; background: #0f172a; border: 1px solid var(--border); border-radius: 5px; color: var(--text); font-size: 1em; }");
    sb.AppendLine("  input:focus { border-color: var(--primary); outline: none; }");
    sb.AppendLine("  .btn { padding: 12px 24px; background: var(--success); color: #0f172a; border: none; border-radius: 5px; cursor: pointer; font-size: 1em; font-weight: bold; width: 100%; transition: all 0.2s; }");
    sb.AppendLine("  .btn:hover { opacity: 0.9; }");
    sb.AppendLine("  .alert-saved { background: rgba(34, 197, 94, 0.15); border: 1px solid var(--success); color: var(--success); padding: 12px; border-radius: 6px; margin-bottom: 20px; text-align: center; font-weight: 600; display: none; }");
    sb.AppendLine("</style>");
    sb.AppendLine("</head><body>");
    sb.AppendLine("<div class='container'>");
    sb.AppendLine("  <a href='/' style='color: var(--primary); text-decoration: none; display: inline-flex; align-items: center; gap: 6px; margin-bottom: 20px;'><i class='fas fa-arrow-left'></i> Volver al Dashboard</a>");
    sb.AppendLine("  <div id='saved-alert' class='alert-saved'><i class='fas fa-circle-check'></i> Configuración guardada correctamente.</div>");
    sb.AppendLine("  <h2><i class='fas fa-sliders'></i> Ajustes de Geocerca y Redes</h2>");
    sb.AppendLine("  <form method='POST' action='/settings'>");
    sb.AppendLine($"    <div class='form-group'><label>Redes WiFi / Prefijos IP Autorizados (Whitelist, separadas por coma):</label><input type='text' name='authorizedSsid' value='{authorizedNet}'></div>");
    sb.AppendLine($"    <div class='form-group'><label>Latitud Base:</label><input type='text' name='latitude' value='{baseLat.ToString(System.Globalization.CultureInfo.InvariantCulture)}'></div>");
    sb.AppendLine($"    <div class='form-group'><label>Longitud Base:</label><input type='text' name='longitude' value='{baseLon.ToString(System.Globalization.CultureInfo.InvariantCulture)}'></div>");
    sb.AppendLine($"    <div class='form-group'><label>Radio Permitido (metros):</label><input type='number' name='radius' value='{baseRadius.ToString(System.Globalization.CultureInfo.InvariantCulture)}'></div>");
    sb.AppendLine("    <button type='submit' class='btn'>Guardar Configuración</button>");
    sb.AppendLine("  </form>");
    sb.AppendLine("</div>");
    sb.AppendLine("<script>");
    sb.AppendLine($"  if ({hasSaved}) {{ document.getElementById('saved-alert').style.display = 'block'; }}");
    sb.AppendLine("</script>");
    sb.AppendLine("</body></html>");
    return Results.Content(sb.ToString(), "text/html", Encoding.UTF8);
});

// Guardar ajustes de settings
app.MapPost("/settings", async (HttpContext context, IConfiguration config) =>
{
    var form = await context.Request.ReadFormAsync();
    var ssid = form["authorizedSsid"].ToString();
    var latStr = form["latitude"].ToString();
    var lonStr = form["longitude"].ToString();
    var radiusStr = form["radius"].ToString();

    double.TryParse(latStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var lat);
    double.TryParse(lonStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var lon);
    double.TryParse(radiusStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var radius);

    try
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(path))
        {
            var json = File.ReadAllText(path);
            var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();
            if (dict.TryGetValue("AgentSettings", out var agentSettingsObj) && agentSettingsObj is JsonElement agentSettings)
            {
                var newAgentSettings = new Dictionary<string, object>();
                foreach (var prop in agentSettings.EnumerateObject())
                {
                    newAgentSettings[prop.Name] = prop.Value.ValueKind switch
                    {
                        JsonValueKind.Number => prop.Value.GetDouble(),
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => prop.Value.GetString() ?? ""
                    };
                }
                newAgentSettings["AuthorizedNetwork"] = ssid;
                newAgentSettings["OriginLatitude"] = lat;
                newAgentSettings["OriginLongitude"] = lon;
                newAgentSettings["AllowedRadiusMeters"] = radius;
                dict["AgentSettings"] = newAgentSettings;
            }
            var newJson = JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, newJson);
        }
    }
    catch { }

    context.Response.Redirect("/settings?saved=true");
});

app.Run();
