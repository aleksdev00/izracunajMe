using System.Globalization;
using Microsoft.Maui.Controls;

namespace DCFormaCalc.Mobile.Converters;

/// <summary>
/// Converts Three.js scene JSON to a complete HTML document with Three.js renderer for WebView.
/// </summary>
public sealed class ThreeJsToHtmlConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string sceneJson || string.IsNullOrWhiteSpace(sceneJson))
        {
            return DefaultHtml("No 3D scene data available");
        }

        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
                <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=3.0, user-scalable=yes">
                <style>
                    body { margin: 0; padding: 0; background: #1a1a1a; overflow: hidden; touch-action: none; }
                    #canvas { display: block; width: 100vw; height: 100vh; }
                    .loading { position: absolute; top: 50%; left: 50%; transform: translate(-50%, -50%); color: #888; font-family: system-ui, sans-serif; }
                    .info-panel { position: absolute; top: 16px; left: 16px; background: rgba(0,0,0,0.7); color: #fff; padding: 12px 16px; border-radius: 8px; font-family: system-ui, sans-serif; font-size: 13px; z-index: 10; pointer-events: none; }
                </style>
            </head>
            <body>
                <div class="loading" id="loading">Loading 3D scene...</div>
                <div class="info-panel" id="info">
                    <div>Drag to rotate | Pinch/Scroll to zoom | Two-finger drag to pan</div>
                    <div id="stats" style="margin-top: 8px; font-size: 11px; color: #aaa;"></div>
                </div>
                <canvas id="canvas"></canvas>
                
                <script type="importmap">
                {
                    "imports": {
                        "three": "https://unpkg.com/three@0.165.0/build/three.module.js",
                        "three/addons/": "https://unpkg.com/three@0.165.0/examples/jsm/"
                    }
                }
                </script>
                
                <script type="module">
                    import * as THREE from 'three';
                    import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
                    
                    const canvas = document.getElementById('canvas');
                    const loading = document.getElementById('loading');
                    const statsEl = document.getElementById('stats');
                    
                    // Scene setup
                    const scene = new THREE.Scene();
                    scene.background = new THREE.Color(0x1a1a1a);
                    
                    // Camera
                    const aspect = window.innerWidth / window.innerHeight;
                    const camera = new THREE.PerspectiveCamera(60, aspect, 1, 100000);
                    camera.position.set(0, -5000, 3000);
                    camera.lookAt(0, 0, 0);
                    
                    // Renderer
                    const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
                    renderer.setSize(window.innerWidth, window.innerHeight);
                    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
                    renderer.shadowMap.enabled = true;
                    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
                    renderer.toneMapping = THREE.ACESFilmicToneMapping;
                    renderer.toneMappingExposure = 1.0;
                    
                    // Controls
                    const controls = new OrbitControls(camera, canvas);
                    controls.enableDamping = true;
                    controls.dampingFactor = 0.05;
                    controls.enablePan = true;
                    controls.minDistance = 500;
                    controls.maxDistance = 20000;
                    controls.maxPolarAngle = Math.PI / 2 - 0.01;
                    controls.target.set(0, 0, 1000);
                    
                    // Lights
                    const ambient = new THREE.AmbientLight(0xffffff, 0.6);
                    scene.add(ambient);
                    
                    const dirLight = new THREE.DirectionalLight(0xffffff, 1.0);
                    dirLight.position.set(2000, 2000, 4000);
                    dirLight.castShadow = true;
                    dirLight.shadow.mapSize.width = 2048;
                    dirLight.shadow.mapSize.height = 2048;
                    dirLight.shadow.camera.near = 100;
                    dirLight.shadow.camera.far = 10000;
                    dirLight.shadow.camera.left = -3000;
                    dirLight.shadow.camera.right = 3000;
                    dirLight.shadow.camera.top = 3000;
                    dirLight.shadow.camera.bottom = -3000;
                    scene.add(dirLight);
                    
                    const fillLight = new THREE.DirectionalLight(0xffffff, 0.3);
                    fillLight.position.set(-2000, -2000, 2000);
                    scene.add(fillLight);
                    
                    // Load scene data
                    const sceneData = {{sceneJson}};
                    
                    // Build materials map
                    const materials = new Map();
                    if (sceneData.materials) {
                        for (const matData of sceneData.materials) {
                            let material;
                            switch (matData.type) {
                                case 'MeshStandardMaterial':
                                    material = new THREE.MeshStandardMaterial({
                                        color: matData.color,
                                        roughness: matData.roughness ?? 0.7,
                                        metalness: matData.metalness ?? 0.1,
                                        transparent: matData.transparent ?? false,
                                        opacity: matData.opacity ?? 1.0,
                                        side: THREE.DoubleSide
                                    });
                                    break;
                                default:
                                    material = new THREE.MeshStandardMaterial({ color: matData.color ?? 0x999999 });
                            }
                            material.uuid = matData.uuid;
                            materials.set(matData.uuid, material);
                        }
                    }
                    
                    // Build geometries map
                    const geometries = new Map();
                    if (sceneData.geometries) {
                        for (const geomData of sceneData.geometries) {
                            let geometry;
                            switch (geomData.type) {
                                case 'BoxGeometry':
                                    geometry = new THREE.BoxGeometry(geomData.data.width, geomData.data.height, geomData.data.depth);
                                    break;
                                case 'PlaneGeometry':
                                    geometry = new THREE.PlaneGeometry(geomData.data.width, geomData.data.height);
                                    break;
                                default:
                                    geometry = new THREE.BoxGeometry(100, 100, 100);
                            }
                            geometry.uuid = geomData.uuid;
                            geometries.set(geomData.uuid, geometry);
                        }
                    }
                    
                    // Create objects
                    if (sceneData.objects) {
                        for (const objData of sceneData.objects) {
                            const geometry = geometries.get(objData.geometry);
                            const material = materials.get(objData.material);
                            
                            if (!geometry || !material) continue;
                            
                            let mesh;
                            if (objData.type === 'Mesh') {
                                mesh = new THREE.Mesh(geometry, material);
                            } else {
                                mesh = new THREE.Mesh(geometry, material);
                            }
                            
                            if (objData.position) {
                                mesh.position.set(objData.position.x, objData.position.y, objData.position.z ?? 0);
                            }
                            if (objData.rotation) {
                                mesh.rotation.set(objData.rotation.x ?? 0, objData.rotation.y ?? 0, objData.rotation.z ?? 0);
                            }
                            if (objData.scale) {
                                mesh.scale.set(objData.scale.x, objData.scale.y, objData.scale.z);
                            }
                            
                            mesh.castShadow = true;
                            mesh.receiveShadow = true;
                            mesh.uuid = objData.uuid;
                            
                            scene.add(mesh);
                        }
                    }
                    
                    // Add grid helper
                    const gridSize = Math.max(
                        sceneData.metadata?.roomWidth ?? 4000,
                        sceneData.metadata?.roomDepth ?? 3000
                    );
                    const grid = new THREE.GridHelper(gridSize, gridSize / 100, 0x444444, 0x333333);
                    grid.position.y = 0.1;
                    scene.add(grid);
                    
                    // Add axes helper
                    const axes = new THREE.AxesHelper(1000);
                    scene.add(axes);
                    
                    loading.style.display = 'none';
                    
                    // Animation loop
                    let frameCount = 0;
                    const startTime = performance.now();
                    
                    function animate() {
                        requestAnimationFrame(animate);
                        
                        controls.update();
                        renderer.render(scene, camera);
                        
                        // Stats
                        frameCount++;
                        const elapsed = (performance.now() - startTime) / 1000;
                        const fps = Math.round(frameCount / elapsed);
                        statsEl.textContent = `FPS: ${fps} | Objects: ${scene.children.length}`;
                    }
                    
                    animate();
                    
                    // Handle resize
                    window.addEventListener('resize', () => {
                        const width = window.innerWidth;
                        const height = window.innerHeight;
                        camera.aspect = width / height;
                        camera.updateProjectionMatrix();
                        renderer.setSize(width, height);
                    });
                    
                    // Touch handling for mobile
                    let touchStart = null;
                    canvas.addEventListener('touchstart', (e) => {
                        if (e.touches.length === 1) {
                            touchStart = { x: e.touches[0].clientX, y: e.touches[0].clientY };
                        }
                    }, { passive: true });
                    
                    // Prevent context menu
                    canvas.addEventListener('contextmenu', (e) => e.preventDefault());
                </script>
            </body>
            </html>
            """;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

    private static string DefaultHtml(string message) => $$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta name="viewport" content="width=device-width, initial-scale=1.0">
            <style>
                body { margin: 0; padding: 20px; background: #1a1a1a; font-family: system-ui, sans-serif; color: #888; display: flex; align-items: center; justify-content: center; height: 100vh; }
                .message { text-align: center; }
            </style>
        </head>
        <body>
            <div class="message">{{message}}</div>
        </body>
        </html>
        """;
}