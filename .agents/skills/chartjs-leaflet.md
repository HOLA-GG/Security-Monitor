# Chart.js & Leaflet.js Skill Guide

## Chart.js Configuration for Premium Glassmorphism UI
To create responsive, interactive charts that match a dark/glassmorphism design system.

### Responsive Donut Chart Setup
```javascript
const ctx = document.getElementById('conn-chart').getContext('2d');
const config = {
    type: 'doughnut',
    data: {
        labels: ['Active', 'Alarm', 'Inactive'],
        datasets: [{
            data: [0, 0, 0],
            backgroundColor: [
                'rgba(59, 130, 246, 0.6)',
                'rgba(239, 68, 68, 0.6)',
                'rgba(156, 163, 175, 0.4)'
            ],
            borderColor: [
                'rgba(59, 130, 246, 1)',
                'rgba(239, 68, 68, 1)',
                'rgba(156, 163, 175, 1)'
            ],
            borderWidth: 1.5
        }]
    },
    options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
            legend: {
                position: 'bottom',
                labels: {
                    color: 'rgba(243, 244, 246, 0.8)',
                    font: {
                        family: 'Inter',
                        size: 12
                    }
                }
            }
        },
        cutout: '70%'
    }
};
const connChart = new Chart(ctx, config);
```

### Dynamic Chart Data Update
```javascript
function updateChartData(chart, dataArray) {
    chart.data.datasets[0].data = dataArray;
    chart.update();
}
```

## Leaflet.js Mapping for Agent Location Tracking
Initialize interactive maps with dark-mode tile layers and custom markers.

### Map Initialization
```javascript
const map = L.map('map-container').setView([0, 0], 2);
L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
    attribution: '&copy; OpenStreetMap contributors &copy; CARTO',
    subdomains: 'abcd',
    maxZoom: 20
}).addTo(map);
```

### Custom Glassmorphism Popups & Icons
```javascript
const customIcon = L.divIcon({
    className: 'custom-pulse-marker',
    html: '<div class="pulse-ring"></div><div class="marker-core"></div>',
    iconSize: [20, 20]
});

const marker = L.marker([lat, lng], { icon: customIcon }).addTo(map);
marker.bindPopup(`
    <div class="glass-popup">
        <h4>${machineName}</h4>
        <p>IP: ${ipAddress}</p>
        <p>Status: ${status}</p>
    </div>
`);
```
