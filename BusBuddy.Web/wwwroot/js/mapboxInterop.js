let mapboxGlLoader;

export async function initMap(elementId, accessToken, lng, lat, zoom) {
    if (!mapboxGlLoader) {
        mapboxGlLoader = new Promise((resolve, reject) => {
            const link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = 'https://api.mapbox.com/mapbox-gl-js/v3.7.0/mapbox-gl.css';
            document.head.appendChild(link);
            const script = document.createElement('script');
            script.src = 'https://api.mapbox.com/mapbox-gl-js/v3.7.0/mapbox-gl.js';
            script.onload = () => resolve(window.mapboxgl);
            script.onerror = reject;
            document.head.appendChild(script);
        });
    }

    const mapboxgl = await mapboxGlLoader;
    mapboxgl.accessToken = accessToken;
    new mapboxgl.Map({
        container: elementId,
        style: 'mapbox://styles/mapbox/streets-v12',
        center: [lng, lat],
        zoom,
    });
}