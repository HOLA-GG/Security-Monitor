document.addEventListener('DOMContentLoaded', () => {
    const accountName = new URLSearchParams(window.location.search).get('account') || 'DEFAULT_USER';
    let map = null;
    let markersGroup = null;
    let allSoldiers = [];
    let activeFilter = 'all';
    let searchQuery = '';
    let selectedHwId = null;
    let connChart = null;

    function initMap() {
        const mapElement = document.getElementById('map');
        if (!mapElement) return;

        map = L.map('map', {
            center: [20, 0],
            zoom: 2,
            zoomControl: false,
            attributionControl: false
        });

        L.control.zoom({ position: 'bottomright' }).addTo(map);

        L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
            maxZoom: 19
        }).addTo(map);

        markersGroup = L.layerGroup().addTo(map);
    }

    function getStatusBadge(isAlarm) {
        if (isAlarm === 1) {
            return `<span class="badge badge-alarm"><span class="pulse-dot"></span>ALERTA</span>`;
        }
        return `<span class="badge badge-online"><span class="pulse-dot"></span>SEGURO</span>`;
    }

    function updateKPIs(soldiers) {
        document.getElementById('kpi-total').textContent = soldiers.length;
        
        const safeCount = soldiers.filter(s => s.is_alarm === 0).length;
        document.getElementById('kpi-safe').textContent = safeCount;

        const alarmCount = soldiers.filter(s => s.is_alarm === 1).length;
        const alarmCard = document.getElementById('kpi-alerts').closest('.metric-card');
        document.getElementById('kpi-alerts').textContent = alarmCount;
        
        if (alarmCount > 0) {
            alarmCard.classList.add('alert-active');
        } else {
            alarmCard.classList.remove('alert-active');
        }

        const now = new Date();
        const timeString = now.toTimeString().split(' ')[0];
        document.getElementById('kpi-time').textContent = timeString;
    }

    function renderTable(soldiers) {
        const tbody = document.getElementById('soldiers-tbody');
        if (!tbody) return;

        if (soldiers.length === 0) {
            tbody.innerHTML = `
                <tr>
                    <td colspan="6" class="no-agents">
                        No se encontraron soldados con los criterios de búsqueda.
                    </td>
                </tr>
            `;
            return;
        }

        tbody.innerHTML = soldiers.map(s => `
            <tr data-hw-id="${s.hw_id}">
                <td>${getStatusBadge(s.is_alarm)}</td>
                <td>
                    <div style="font-weight: 600;">${escapeHTML(s.hostname)}</div>
                    <div class="hw-id">${escapeHTML(s.hw_id.substring(0, 16))}...</div>
                </td>
                <td style="font-family: var(--font-mono);">${escapeHTML(s.mac_address)}</td>
                <td>
                    <div>${escapeHTML(s.local_ip)}</div>
                    <div style="font-size: 0.75rem; color: var(--text-dim);">${escapeHTML(s.ssid)}</div>
                </td>
                <td>${escapeHTML(s.connection_type)}</td>
                <td>${escapeHTML(s.last_seen)}</td>
            </tr>
        `).join('');

        tbody.querySelectorAll('tr').forEach(tr => {
            tr.addEventListener('click', () => {
                const hwId = tr.getAttribute('data-hw-id');
                const soldier = allSoldiers.find(s => s.hw_id === hwId);
                if (soldier) showDetails(soldier);
            });
        });
    }

    function renderSidebarList(soldiers) {
        const container = document.getElementById('agent-list');
        if (!container) return;

        if (soldiers.length === 0) {
            container.innerHTML = `<div style="text-align: center; color: var(--text-dim); font-size: 0.8rem; padding: 1rem 0;">Ninguno</div>`;
            return;
        }

        container.innerHTML = soldiers.map(s => `
            <div class="agent-item ${selectedHwId === s.hw_id ? 'selected' : ''}" data-hw-id="${s.hw_id}">
                <div class="agent-item-info">
                    <div class="agent-item-name">${escapeHTML(s.hostname)}</div>
                    <div class="agent-item-ip">${escapeHTML(s.local_ip)}</div>
                </div>
                ${s.is_alarm === 1 ? '<span style="color: var(--danger-color); font-size: 1rem;">⚠️</span>' : '<span style="color: var(--success-color); font-size: 0.8rem;">●</span>'}
            </div>
        `).join('');

        container.querySelectorAll('.agent-item').forEach(item => {
            item.addEventListener('click', () => {
                const hwId = item.getAttribute('data-hw-id');
                const soldier = allSoldiers.find(s => s.hw_id === hwId);
                if (soldier) {
                    showDetails(soldier);
                    focusOnMap(soldier);
                }
            });
        });
    }

    function updateMap(soldiers) {
        if (!map || !markersGroup) return;
        markersGroup.clearLayers();

        const latLngs = [];

        soldiers.forEach(s => {
            if (s.latitude && s.longitude) {
                const lat = parseFloat(s.latitude);
                const lon = parseFloat(s.longitude);
                latLngs.push([lat, lon]);

                const markerColor = s.is_alarm === 1 ? '#f43f5e' : '#10b981';
                const pulseClass = s.is_alarm === 1 ? 'marker-pulse-alarm' : '';

                const marker = L.circleMarker([lat, lon], {
                    radius: 8,
                    fillColor: markerColor,
                    color: '#fff',
                    weight: 2,
                    opacity: 1,
                    fillOpacity: 0.8
                });

                const popupContent = `
                    <div class="map-popup-title">${escapeHTML(s.hostname)}</div>
                    <div class="map-popup-detail">IP Local: <span>${escapeHTML(s.local_ip)}</span></div>
                    <div class="map-popup-detail">Estado: <span>${s.is_alarm === 1 ? 'ALERTA' : 'Seguro'}</span></div>
                    <div class="map-popup-detail">Reporte: <span>${escapeHTML(s.last_seen)}</span></div>
                `;

                marker.bindPopup(popupContent);
                
                marker.on('click', () => {
                    showDetails(s);
                });

                markersGroup.addLayer(marker);
            }
        });

        if (latLngs.length > 0 && map.getZoom() <= 2) {
            map.fitBounds(L.latLngBounds(latLngs), { padding: [50, 50], maxZoom: 10 });
        }
    }

    function focusOnMap(soldier) {
        if (!map || !soldier.latitude || !soldier.longitude) return;
        const lat = parseFloat(soldier.latitude);
        const lon = parseFloat(soldier.longitude);
        map.setView([lat, lon], 12);

        markersGroup.eachLayer(layer => {
            if (layer.getLatLng().lat === lat && layer.getLatLng().lng === lon) {
                layer.openPopup();
            }
        });
    }

    function showDetails(soldier) {
        selectedHwId = soldier.hw_id;
        
        document.querySelectorAll('.agent-item').forEach(item => {
            if (item.getAttribute('data-hw-id') === soldier.hw_id) {
                item.classList.add('selected');
            } else {
                item.classList.remove('selected');
            }
        });

        document.getElementById('drawer-hostname').textContent = soldier.hostname;
        
        let statusHtml = '';
        if (soldier.is_alarm === 1) {
            statusHtml = `
                <div class="alarm-banner">
                    <strong>Alerta de Seguridad Detectada</strong>
                    ${escapeHTML(soldier.alarm_reason || 'Razón no especificada')}
                </div>
            `;
        } else {
            statusHtml = `
                <div style="background: rgba(16, 185, 129, 0.08); border: 1px solid var(--success-color); border-radius: 8px; padding: 1rem; color: var(--success-color); font-size: 0.85rem; font-weight: 600; text-align: center; text-transform: uppercase;">
                    Dispositivo Protegido e Íntegro
                </div>
            `;
        }
        document.getElementById('drawer-status-area').innerHTML = statusHtml;

        document.getElementById('val-hwid').textContent = soldier.hw_id;
        document.getElementById('val-mac').textContent = soldier.mac_address;
        document.getElementById('val-ip').textContent = soldier.local_ip;
        document.getElementById('val-connection').textContent = soldier.connection_type;
        document.getElementById('val-ssid').textContent = soldier.ssid || 'N/A';
        document.getElementById('val-lat').textContent = soldier.latitude || '0.0';
        document.getElementById('val-lon').textContent = soldier.longitude || '0.0';
        document.getElementById('val-seen').textContent = soldier.last_seen;

        document.getElementById('drawer-overlay').classList.add('active');
        document.getElementById('drawer').classList.add('active');
    }

    function closeDrawer() {
        selectedHwId = null;
        document.querySelectorAll('.agent-item').forEach(item => item.classList.remove('selected'));
        document.getElementById('drawer-overlay').classList.remove('active');
        document.getElementById('drawer').classList.remove('active');
    }

    function applyFilterAndSearch() {
        let filtered = allSoldiers;

        if (activeFilter === 'safe') {
            filtered = filtered.filter(s => s.is_alarm === 0);
        } else if (activeFilter === 'alarm') {
            filtered = filtered.filter(s => s.is_alarm === 1);
        }

        if (searchQuery) {
            const query = searchQuery.toLowerCase();
            filtered = filtered.filter(s => 
                s.hostname.toLowerCase().includes(query) ||
                s.hw_id.toLowerCase().includes(query) ||
                s.local_ip.toLowerCase().includes(query) ||
                (s.ssid && s.ssid.toLowerCase().includes(query)) ||
                s.connection_type.toLowerCase().includes(query)
            );
        }

        renderTable(filtered);
        renderSidebarList(filtered);
        updateMap(filtered);
    }

    function fetchData(isInitial = false) {
        fetch(`/api/soldiers?account=${encodeURIComponent(accountName)}`)
            .then(res => res.json())
            .then(data => {
                allSoldiers = data;
                updateKPIs(allSoldiers);
                applyFilterAndSearch();
                
                if (isInitial && selectedHwId) {
                    const activeSoldier = allSoldiers.find(s => s.hw_id === selectedHwId);
                    if (activeSoldier) showDetails(activeSoldier);
                }
            })
            .catch(err => console.error(err));
    }

    function escapeHTML(str) {
        if (!str) return '';
        return str.replace(/[&<>'"]/g, 
            tag => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;' }[tag] || tag)
        );
    }

    function initChart() {
        const ctx = document.getElementById('conn-chart');
        if (!ctx) return;
        connChart = new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels: ['WiFi', 'Ethernet', 'Móvil'],
                datasets: [{
                    data: [0, 0, 0],
                    backgroundColor: ['#38bdf8', '#10b981', '#f59e0b'],
                    borderColor: 'rgba(0,0,0,0)',
                    borderWidth: 0,
                    hoverOffset: 6
                }]
            },
            options: {
                responsive: false,
                cutout: '72%',
                plugins: { legend: { display: false }, tooltip: { callbacks: {
                    label: ctx => ` ${ctx.label}: ${ctx.raw}`
                }}},
                animation: { duration: 400 }
            }
        });
    }

    function fetchStats() {
        fetch(`/api/stats?account=${encodeURIComponent(accountName)}`)
            .then(r => r.json())
            .then(d => {
                if (connChart) {
                    connChart.data.datasets[0].data = [
                        d.connections.wifi,
                        d.connections.ethernet,
                        d.connections.mobile
                    ];
                    connChart.update();
                }
            })
            .catch(() => {});
    }

    initMap();
    initChart();
    fetchData(true);
    fetchStats();
    setInterval(fetchData, 5000);
    setInterval(fetchStats, 5000);

    const searchInput = document.getElementById('search-input');
    if (searchInput) {
        searchInput.addEventListener('input', (e) => {
            searchQuery = e.target.value;
            applyFilterAndSearch();
        });
    }

    document.querySelectorAll('.filter-btn').forEach(btn => {
        btn.addEventListener('click', () => {
            document.querySelectorAll('.filter-btn').forEach(b => b.classList.remove('active'));
            btn.classList.add('active');
            activeFilter = btn.getAttribute('data-filter');
            applyFilterAndSearch();
        });
    });

    const closeBtn = document.getElementById('close-drawer');
    const overlay = document.getElementById('drawer-overlay');
    if (closeBtn) closeBtn.addEventListener('click', closeDrawer);
    if (overlay) overlay.addEventListener('click', closeDrawer);
});
