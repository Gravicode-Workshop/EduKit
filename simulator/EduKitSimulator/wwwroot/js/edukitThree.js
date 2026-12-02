import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { DRACOLoader } from 'three/addons/loaders/DRACOLoader.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';

let scene, camera, renderer, controls, clock;
let containerEl, labelsLayerEl, dotNetRef;
let rafId = null;
let resizeObserver = null;

// Named interactive 3D references
const refs = {
    oledScreen: null,
    joyPivot: null,
    encKnob: null,
    potKnob: null,
    servoArm: null,
    motorWheel: null,
    pwrSlider: null,
    rgbMeshes: new Array(8).fill(null),
    rgbLights: [],
    statusLeds: {},
    touchMeshes: new Array(4).fill(null),
    btnMeshes: {},
    btnBaseY: {},
    pwrSliderBaseX: 0,
    selectionRing: null,
    virtualBenchGroup: []
};

// Dynamic OLED CanvasTexture (256x128 crisp 2x retina SSD1306)
const oledCanvas = document.createElement('canvas');
oledCanvas.width = 256;
oledCanvas.height = 128;
const oledCtx = oledCanvas.getContext('2d');
const oledTexture = new THREE.CanvasTexture(oledCanvas);
oledTexture.flipY = false;
oledTexture.colorSpace = THREE.SRGBColorSpace;
oledTexture.anisotropy = 8;

// Raycasting & interactive hit targets
const raycaster = new THREE.Raycaster();
const pointer = new THREE.Vector2();
const clickableTargets = []; // { mesh, compId, action }
let componentCatalog = [];
let showLabels = true;
let showBenchActuators = true;
let autoRotate = false;
let selectedCompId = null;

// Smooth camera animation state
let camAnim = null; // { targetPos, targetLook, progress }

// Hardware state snapshot + smooth animation interpolators
let latestState = null;
let curJoyX = 0, curJoyY = 0, curPotRad = 0, curEncRad = 0, curServoRad = 0;
let wheelAngle = 0;
let lastBuzzerSeq = -1;
let audioCtx = null;

// Map Blender mesh name -> (componentId, interactiveAction)
const MESH_INTERACTION_MAP = {
    'EDUKIT_OLED_SCREEN': { compId: 'DS1', action: null },
    'OLED_Glass_Bezel': { compId: 'DS1', action: null },
    'OLED_Carrier_PCB': { compId: 'DS1', action: null },
    'EDUKIT_BTN_RESET': { compId: 'SW1', action: 'BTN_RESET' },
    'EDUKIT_BTN_BOOT': { compId: 'SW2', action: 'BTN_BOOT' },
    'EDUKIT_BTN_UP': { compId: 'DPAD', action: 'BTN_UP' },
    'EDUKIT_BTN_DOWN': { compId: 'DPAD', action: 'BTN_DOWN' },
    'EDUKIT_BTN_LEFT': { compId: 'DPAD', action: 'BTN_LEFT' },
    'EDUKIT_BTN_RIGHT': { compId: 'DPAD', action: 'BTN_RIGHT' },
    'EDUKIT_PWR_SLIDER': { compId: 'SW3', action: 'TOGGLE_POWER' },
    'EDUKIT_USBC_SHELL': { compId: 'J1', action: 'TOGGLE_USB' },
    'EDUKIT_TOUCH_1': { compId: 'TOUCH', action: 'TOUCH_1' },
    'EDUKIT_TOUCH_2': { compId: 'TOUCH', action: 'TOUCH_2' },
    'EDUKIT_TOUCH_3': { compId: 'TOUCH', action: 'TOUCH_3' },
    'EDUKIT_TOUCH_4': { compId: 'TOUCH', action: 'TOUCH_4' },
    'Joy_Cap_Top': { compId: 'U16', action: 'JOY_NUDGE' },
    'Joy_Cap_Base': { compId: 'U16', action: 'JOY_NUDGE' },
    'Joy_Cap_Dimple': { compId: 'U16', action: 'JOY_NUDGE' },
    'Joy_Gimbal_Metal': { compId: 'U16', action: 'JOY_NUDGE' },
    'Enc_Knob_Main': { compId: 'SW8', action: 'ENCODER_STEP' },
    'Enc_Knob_Cap': { compId: 'SW8', action: 'ENCODER_STEP' },
    'Enc_Knob_Marker': { compId: 'SW8', action: 'ENCODER_STEP' },
    'Pot_Body_Knob': { compId: 'RV1', action: 'POT_STEP' },
    'Pot_Skirt': { compId: 'RV1', action: 'POT_STEP' },
    'Pot_Pointer': { compId: 'RV1', action: 'POT_STEP' },
    'EDUKIT_U8_AHT20': { compId: 'U8', action: null },
    'EDUKIT_MK1_MEMS': { compId: 'MK1', action: null },
    'EDUKIT_U4_TP4056': { compId: 'U4', action: null },
    'Servo_Body': { compId: 'EXT_ACT', action: null },
    'Servo_Horn_Arm': { compId: 'EXT_ACT', action: null },
    'Motor_Gearbox': { compId: 'EXT_ACT', action: null },
    'Wheel_Tire': { compId: 'EXT_ACT', action: null },
    'Wheel_Rim': { compId: 'EXT_ACT', action: null }
};
for (let i = 1; i <= 8; i++) {
    MESH_INTERACTION_MAP[`EDUKIT_RGB_${i}`] = { compId: 'LED_RING', action: null };
}

function ensureAudio() {
    if (!audioCtx && typeof window !== 'undefined') {
        const AC = window.AudioContext || window.webkitAudioContext;
        if (AC) audioCtx = new AC();
    }
    if (audioCtx && audioCtx.state === 'suspended') {
        audioCtx.resume().catch(() => {});
    }
}

function playBuzzerTone(freq, ms) {
    try {
        ensureAudio();
        if (!audioCtx || audioCtx.state !== 'running') return;
        const osc = audioCtx.createOscillator();
        const gain = audioCtx.createGain();
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(freq, audioCtx.currentTime);
        gain.gain.setValueAtTime(0.001, audioCtx.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.08, audioCtx.currentTime + 0.01);
        gain.gain.exponentialRampToValueAtTime(0.0001, audioCtx.currentTime + ms / 1000.0);
        osc.connect(gain);
        gain.connect(audioCtx.destination);
        osc.start();
        osc.stop(audioCtx.currentTime + ms / 1000.0 + 0.02);
    } catch { }
}

export function initScene(containerId, labelsId, componentsJson, dotNetObjectRef) {
    disposeScene();

    containerEl = document.getElementById(containerId);
    labelsLayerEl = document.getElementById(labelsId);
    dotNetRef = dotNetObjectRef;
    componentCatalog = JSON.parse(componentsJson);
    if (!containerEl) return false;

    const w = containerEl.clientWidth || 960;
    const h = containerEl.clientHeight || 640;

    scene = new THREE.Scene();
    scene.background = new THREE.Color(0x060911);
    scene.fog = new THREE.FogExp2(0x060911, 0.015);

    camera = new THREE.PerspectiveCamera(38, w / h, 0.1, 180);
    camera.position.set(1.5, 14.8, 15.2);

    renderer = new THREE.WebGLRenderer({ antialias: true, alpha: false, powerPreference: 'high-performance' });
    renderer.setSize(w, h);
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.18;
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    containerEl.innerHTML = '';
    containerEl.appendChild(renderer.domElement);

    // Physically-based Studio Environment Reflections
    const pmrem = new THREE.PMREMGenerator(renderer);
    scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    scene.environmentIntensity = 0.72;
    pmrem.dispose();

    // Studio Lighting Rig
    const hemi = new THREE.HemisphereLight(0xdbeafe, 0x0f172a, 0.85);
    scene.add(hemi);

    const keyLight = new THREE.DirectionalLight(0xffffff, 1.85);
    keyLight.position.set(9, 18, 12);
    keyLight.castShadow = true;
    keyLight.shadow.mapSize.set(2048, 2048);
    keyLight.shadow.camera.near = 2;
    keyLight.shadow.camera.far = 45;
    keyLight.shadow.camera.left = -12;
    keyLight.shadow.camera.right = 14;
    keyLight.shadow.camera.top = 12;
    keyLight.shadow.camera.bottom = -12;
    keyLight.shadow.bias = -0.0005;
    scene.add(keyLight);

    const rimLight = new THREE.DirectionalLight(0x38bdf8, 0.9);
    rimLight.position.set(-12, 9, -11);
    scene.add(rimLight);

    const backFill = new THREE.DirectionalLight(0x818cf8, 0.55);
    backFill.position.set(0, -14, -6);
    scene.add(backFill);

    // Subtle Precision Engineering Bench Grid below PCB
    const grid = new THREE.GridHelper(34, 34, 0x1e3a5f, 0x0f172a);
    grid.position.y = -2.1;
    grid.material.opacity = 0.38;
    grid.material.transparent = true;
    scene.add(grid);

    // Shadow catcher matte floor
    const floorGeo = new THREE.PlaneGeometry(46, 46);
    const floorMat = new THREE.MeshStandardMaterial({ color: 0x060911, roughness: 0.92, metalness: 0.05 });
    const floor = new THREE.Mesh(floorGeo, floorMat);
    floor.rotation.x = -Math.PI / 2;
    floor.position.y = -2.12;
    floor.receiveShadow = true;
    scene.add(floor);

    // Pulsing 3D Component Selection Ring Beacon
    const ringGeo = new THREE.RingGeometry(0.42, 0.56, 36);
    const ringMat = new THREE.MeshBasicMaterial({
        color: 0x38bdf8, side: THREE.DoubleSide, transparent: true, opacity: 0.9
    });
    refs.selectionRing = new THREE.Mesh(ringGeo, ringMat);
    refs.selectionRing.rotation.x = -Math.PI / 2;
    refs.selectionRing.visible = false;
    scene.add(refs.selectionRing);

    // OrbitControls
    controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.dampingFactor = 0.065;
    controls.target.set(1.0, 0.2, 0.2);
    controls.minDistance = 4.2;
    controls.maxDistance = 32.0;
    controls.maxPolarAngle = Math.PI * 0.96;

    // 4 Dynamic Perimeter RGB Ambient PointLights for real board glow
    const lightPositions = [[-2.9, 0.7, -3.7], [2.9, 0.7, -3.7], [-3.8, 0.7, 4.4], [3.8, 0.7, 4.4]];
    refs.rgbLights = lightPositions.map(([x, y, z]) => {
        const pl = new THREE.PointLight(0x00e5ff, 0.65, 5.2, 2.0);
        pl.position.set(x, y, z);
        scene.add(pl);
        return pl;
    });

    // Build clickable invisible hitbox spheres for ALL catalog components (so clicking ANY component works!)
    createCatalogHotspots();

    // Load Blender-enhanced Draco GLB
    const dracoLoader = new DRACOLoader();
    dracoLoader.setDecoderPath('https://cdn.jsdelivr.net/npm/three@0.170.0/examples/jsm/libs/draco/gltf/');
    const gltfLoader = new GLTFLoader();
    gltfLoader.setDRACOLoader(dracoLoader);

    gltfLoader.load(
        '/models/edukit_v1.glb',
        (gltf) => {
            const board = gltf.scene;
            scene.add(board);
            bindBlenderMeshes(board);
            if (dotNetRef) dotNetRef.invokeMethodAsync('On3DModelLoaded').catch(() => {});
        },
        undefined,
        (err) => {
            console.error('Failed to load edukit_v1.glb:', err);
            if (dotNetRef) dotNetRef.invokeMethodAsync('On3DModelError', String(err)).catch(() => {});
        }
    );

    // Pointer interaction (click vs orbit drag discrimination)
    let downX = 0, downY = 0;
    renderer.domElement.addEventListener('pointerdown', (e) => {
        ensureAudio();
        downX = e.clientX; downY = e.clientY;
        camAnim = null; // user takes over camera immediately
    });
    renderer.domElement.addEventListener('pointerup', (e) => {
        if (Math.hypot(e.clientX - downX, e.clientY - downY) < 6) {
            handleCanvasClick(e);
        }
    });
    renderer.domElement.addEventListener('pointermove', handleCanvasHover);

    // Responsive resizing
    resizeObserver = new ResizeObserver(() => {
        if (!containerEl || !renderer || !camera) return;
        const nw = containerEl.clientWidth;
        const nh = containerEl.clientHeight;
        if (nw > 10 && nh > 10) {
            camera.aspect = nw / nh;
            camera.updateProjectionMatrix();
            renderer.setSize(nw, nh);
        }
    });
    resizeObserver.observe(containerEl);

    // Build DOM overlay pins for callouts
    rebuildLabelPins();

    clock = new THREE.Clock();
    animate();
    return true;
}

function createCatalogHotspots() {
    clickableTargets.length = 0;
    const hitMat = new THREE.MeshBasicMaterial({ visible: false });
    for (const c of componentCatalog) {
        const radius = c.id === 'DS1' ? 1.15 : (c.id === 'U2' ? 1.1 : (c.id === 'BT1' ? 2.2 : 0.62));
        const geo = new THREE.SphereGeometry(radius, 12, 10);
        const m = new THREE.Mesh(geo, hitMat);
        m.position.set(c.threeX, c.threeY, c.threeZ);
        scene.add(m);
        clickableTargets.push({ mesh: m, compId: c.id, action: c.interactiveAction || null, isFallback: true });
    }
}

function bindBlenderMeshes(root) {
    refs.virtualBenchGroup = [];
    root.traverse((obj) => {
        const name = obj.name || '';

        if (name === 'EDUKIT_VIRTUAL_SERVO' || name === 'EDUKIT_VIRTUAL_MOTOR') {
            refs.virtualBenchGroup.push(obj);
            obj.visible = showBenchActuators;
        }
        if (name === 'EDUKIT_JOYSTICK_PIVOT') refs.joyPivot = obj;
        if (name === 'EDUKIT_ENCODER_KNOB') refs.encKnob = obj;
        if (name === 'EDUKIT_POT_KNOB') refs.potKnob = obj;
        if (name === 'EDUKIT_SERVO_ARM') refs.servoArm = obj;
        if (name === 'EDUKIT_MOTOR_WHEEL') refs.motorWheel = obj;
        if (name === 'EDUKIT_PWR_SLIDER') {
            refs.pwrSlider = obj;
            refs.pwrSliderBaseX = obj.position.x;
        }

        if (obj.isMesh) {
            obj.castShadow = true;
            obj.receiveShadow = true;

            if (name === 'EDUKIT_OLED_SCREEN') {
                refs.oledScreen = obj;
                obj.material = new THREE.MeshStandardMaterial({
                    map: oledTexture,
                    emissiveMap: oledTexture,
                    emissive: new THREE.Color(0xffffff),
                    emissiveIntensity: 1.35,
                    roughness: 0.14,
                    metalness: 0.05
                });
            }

            // 8x WS2812B LED crystal domes
            const mRgb = name.match(/^EDUKIT_RGB_(\d+)$/);
            if (mRgb) {
                const idx = parseInt(mRgb[1], 10) - 1;
                obj.material = new THREE.MeshStandardMaterial({
                    color: 0xffffff,
                    emissive: new THREE.Color(0x00e5ff),
                    emissiveIntensity: 2.2,
                    roughness: 0.15,
                    metalness: 0.0
                });
                refs.rgbMeshes[idx] = obj;
            }

            // 5x Status LEDs
            if (name.startsWith('EDUKIT_LED_')) {
                const key = name.replace('EDUKIT_LED_', '').toLowerCase();
                obj.material = obj.material.clone();
                refs.statusLeds[key] = obj;
            }

            // 4x Capacitive Touch Pads
            const mTp = name.match(/^EDUKIT_TOUCH_(\d+)$/);
            if (mTp) {
                const idx = parseInt(mTp[1], 10) - 1;
                obj.material = new THREE.MeshStandardMaterial({
                    color: 0x1d4ed8,
                    emissive: new THREE.Color(0x06b6d4),
                    emissiveIntensity: 0.18,
                    roughness: 0.25,
                    transparent: true,
                    opacity: 0.52
                });
                refs.touchMeshes[idx] = obj;
            }

            // 6x Depressable Tactile Button Caps
            if (name.startsWith('EDUKIT_BTN_')) {
                const key = name.replace('EDUKIT_BTN_', '').toLowerCase();
                refs.btnMeshes[key] = obj;
                refs.btnBaseY[key] = obj.position.y;
            }

            // Exact mesh raycast registration (higher priority than sphere hotspots)
            if (MESH_INTERACTION_MAP[name]) {
                const info = MESH_INTERACTION_MAP[name];
                clickableTargets.unshift({ mesh: obj, compId: info.compId, action: info.action, isFallback: false });
            }
        }
    });
}

function handleCanvasHover(e) {
    if (!renderer || !camera) return;
    const rect = renderer.domElement.getBoundingClientRect();
    pointer.x = ((e.clientX - rect.left) / rect.width) * 2 - 1;
    pointer.y = -((e.clientY - rect.top) / rect.height) * 2 + 1;
    raycaster.setFromCamera(pointer, camera);
    const meshes = clickableTargets.map(t => t.mesh);
    const hits = raycaster.intersectObjects(meshes, false);
    renderer.domElement.style.cursor = hits.length > 0 ? 'pointer' : 'grab';
}

function handleCanvasClick(e) {
    if (!renderer || !camera) return;
    const rect = renderer.domElement.getBoundingClientRect();
    pointer.x = ((e.clientX - rect.left) / rect.width) * 2 - 1;
    pointer.y = -((e.clientY - rect.top) / rect.height) * 2 + 1;
    raycaster.setFromCamera(pointer, camera);

    // Prefer exact named physical meshes first, then fallback hotspots
    const exactTargets = clickableTargets.filter(t => !t.isFallback);
    let hits = raycaster.intersectObjects(exactTargets.map(t => t.mesh), false);
    let hitEntry = null;
    if (hits.length > 0) {
        hitEntry = exactTargets.find(t => t.mesh === hits[0].object);
    } else {
        const fallbackTargets = clickableTargets.filter(t => t.isFallback);
        hits = raycaster.intersectObjects(fallbackTargets.map(t => t.mesh), false);
        if (hits.length > 0) {
            hitEntry = fallbackTargets.find(t => t.mesh === hits[0].object);
        }
    }

    if (hitEntry && dotNetRef) {
        highlightComponent(hitEntry.compId);
        dotNetRef.invokeMethodAsync('On3DComponentClicked', hitEntry.compId, hitEntry.action || '').catch(() => {});
    }
}

export function updateHardwareState(state) {
    latestState = state;
    if (!state) return;

    // Trigger real browser Web Audio piezo beep on monotonic sequence change
    if (state.buzzer && state.buzzer.seq !== lastBuzzerSeq) {
        if (lastBuzzerSeq !== -1 && !state.buzzer.muted && state.powered) {
            playBuzzerTone(state.buzzer.freq, state.buzzer.ms);
        }
        lastBuzzerSeq = state.buzzer.seq;
    }

    // Update 8x WS2812B RGB LEDs
    const rgb = state.rgb || [];
    for (let i = 0; i < 8; i++) {
        const m = refs.rgbMeshes[i];
        const hex = state.powered ? (rgb[i] || '#000000') : '#0b1120';
        const col = new THREE.Color(hex);
        if (m && m.material) {
            m.material.color.copy(col);
            m.material.emissive.copy(col);
            const lum = col.r * 0.3 + col.g * 0.6 + col.b * 0.1;
            m.material.emissiveIntensity = state.powered ? Math.max(0.25, lum * 4.2) : 0.0;
        }
    }
    // Sync 4 ambient perimeter RGB PointLights with crown & feet LEDs
    const lightIdx = [0, 1, 6, 7];
    refs.rgbLights.forEach((pl, i) => {
        const hex = state.powered ? (rgb[lightIdx[i]] || '#000000') : '#000000';
        const col = new THREE.Color(hex);
        pl.color.copy(col);
        const lum = col.r * 0.3 + col.g * 0.6 + col.b * 0.1;
        pl.intensity = state.powered ? lum * 1.15 : 0.0;
    });

    // Update 5x Status LEDs (PWR, CHRG, FULL, LOWBAT, RLY)
    const ledMap = {
        pwr: { on: state.leds?.pwr, col: 0x22c55e },
        chrg: { on: state.leds?.chrg, col: 0xef4444 },
        full: { on: state.leds?.full, col: 0x22c55e },
        lowbat: { on: state.leds?.lowBat, col: 0xff1e2d },
        rly: { on: state.leds?.rly, col: 0xfacc15 }
    };
    for (const [k, cfg] of Object.entries(ledMap)) {
        const m = refs.statusLeds[k];
        if (m && m.material) {
            m.material.emissive = new THREE.Color(cfg.col);
            m.material.emissiveIntensity = cfg.on ? 3.5 : 0.04;
        }
    }

    // Update 4x Capacitive Touch Pads glow
    const touches = state.inputs?.touch || [];
    for (let i = 0; i < 4; i++) {
        const m = refs.touchMeshes[i];
        if (m && m.material) {
            const on = !!touches[i] && state.powered;
            m.material.emissiveIntensity = on ? 2.8 : 0.16;
            m.material.opacity = on ? 0.92 : 0.48;
        }
    }

    // Render live 128x64 OLED display canvas
    renderOledCanvas(state.oled, state.powered);
}

function renderOledCanvas(oled, powered) {
    const ctx = oledCtx;
    ctx.fillStyle = '#030712';
    ctx.fillRect(0, 0, 256, 128);

    if (!powered || !oled || oled.mode === 'off') {
        oledTexture.needsUpdate = true;
        return;
    }

    // Subtle SSD1306 top yellow-cyan header divider (classic dual-zone OLED look!)
    ctx.fillStyle = '#00E5FF';
    ctx.font = 'bold 16px "JetBrains Mono", monospace';
    ctx.textBaseline = 'top';
    ctx.fillText((oled.title || 'EduKit v1.0').slice(0, 18), 8, 5);

    // WiFi icon top-right
    ctx.strokeStyle = '#38BDF8';
    ctx.lineWidth = 2;
    ctx.beginPath(); ctx.arc(240, 18, 10, Math.PI * 1.2, Math.PI * 1.8); ctx.stroke();
    ctx.beginPath(); ctx.arc(240, 18, 5.5, Math.PI * 1.2, Math.PI * 1.8); ctx.stroke();
    ctx.fillStyle = '#38BDF8';
    ctx.beginPath(); ctx.arc(240, 19, 2, 0, Math.PI * 2); ctx.fill();

    // Header separator line
    ctx.strokeStyle = 'rgba(56,189,248,0.45)';
    ctx.lineWidth = 1.5;
    ctx.beginPath(); ctx.moveTo(4, 26); ctx.lineTo(252, 26); ctx.stroke();

    if (oled.mode === 'face') {
        // Expressive animated Robot Mascot Face!
        const emo = oled.emotion || 'happy';
        ctx.strokeStyle = '#38BDF8';
        ctx.fillStyle = '#38BDF8';
        ctx.lineWidth = 4;

        // Left Eye
        if (emo === 'sleepy') {
            ctx.beginPath(); ctx.moveTo(64, 58); ctx.lineTo(96, 58); ctx.stroke();
        } else if (emo === 'alert') {
            ctx.beginPath(); ctx.moveTo(80, 42); ctx.lineTo(96, 70); ctx.lineTo(64, 70); ctx.closePath(); ctx.stroke();
        } else {
            ctx.beginPath(); ctx.arc(80, 56, 15, 0, Math.PI * 2); ctx.stroke();
            ctx.beginPath(); ctx.arc(83, 55, emo === 'excited' ? 8 : 5, 0, Math.PI * 2); ctx.fill();
        }

        // Right Eye
        if (emo === 'wink' || emo === 'sleepy') {
            ctx.beginPath(); ctx.arc(176, 60, 14, Math.PI * 1.15, Math.PI * 1.85); ctx.stroke();
        } else if (emo === 'alert') {
            ctx.beginPath(); ctx.moveTo(176, 42); ctx.lineTo(192, 70); ctx.lineTo(160, 70); ctx.closePath(); ctx.stroke();
        } else {
            ctx.beginPath(); ctx.arc(176, 56, 15, 0, Math.PI * 2); ctx.stroke();
            ctx.beginPath(); ctx.arc(179, 55, emo === 'excited' ? 8 : 5, 0, Math.PI * 2); ctx.fill();
        }

        // Mouth
        ctx.beginPath();
        if (emo === 'alert') {
            ctx.arc(128, 92, 10, 0, Math.PI * 2);
        } else if (emo === 'sleepy') {
            ctx.moveTo(112, 86); ctx.lineTo(144, 86);
        } else if (emo === 'excited') {
            ctx.arc(128, 76, 22, 0.15 * Math.PI, 0.85 * Math.PI);
            ctx.closePath();
        } else {
            ctx.arc(128, 72, 22, 0.2 * Math.PI, 0.8 * Math.PI);
        }
        ctx.stroke();

        // Bottom telemetry bar
        ctx.fillStyle = '#BAE6FD';
        ctx.font = '13px "JetBrains Mono", monospace';
        ctx.fillText((oled.line3 || '').slice(0, 28), 8, 107);
    } else if (oled.mode === 'piano') {
        // Equalizer bars + active note
        const bars = oled.bars || [6, 8, 6, 8, 6, 8, 6, 8];
        for (let i = 0; i < 8; i++) {
            const bh = Math.max(4, Math.min(54, bars[i] * 1.8));
            ctx.fillStyle = i < 2 ? '#06B6D4' : (i < 4 ? '#10B981' : (i < 6 ? '#F59E0B' : '#EC4899'));
            ctx.fillRect(14 + i * 29, 98 - bh, 20, bh);
        }
        ctx.fillStyle = '#E0F2FE';
        ctx.font = 'bold 13px "JetBrains Mono", monospace';
        ctx.fillText((oled.line2 || '').slice(0, 28), 8, 106);
    } else {
        // Structured Telemetry / Alarm / Weather / Self-Test Screen
        if (oled.mode === 'alarm' && oled.emotion === 'alert') {
            ctx.strokeStyle = '#FF4455';
            ctx.lineWidth = 4;
            ctx.strokeRect(3, 3, 250, 122);
        }
        ctx.fillStyle = '#E0F2FE';
        ctx.font = 'bold 16px "JetBrains Mono", monospace';
        ctx.fillText((oled.line1 || '').slice(0, 24), 8, 36);
        ctx.fillStyle = '#7DD3FC';
        ctx.font = '15px "JetBrains Mono", monospace';
        ctx.fillText((oled.line2 || '').slice(0, 26), 8, 66);
        ctx.fillStyle = oled.mode === 'alarm' && oled.emotion === 'alert' ? '#FCA5A5' : '#34D399';
        ctx.font = 'bold 14px "JetBrains Mono", monospace';
        ctx.fillText((oled.line3 || '').slice(0, 28), 8, 98);
    }

    oledTexture.needsUpdate = true;
}

function animate() {
    rafId = requestAnimationFrame(animate);
    const dt = Math.min(clock.getDelta(), 0.05);
    const elapsed = clock.elapsedTime;

    if (controls) {
        controls.autoRotate = autoRotate;
        controls.autoRotateSpeed = 1.1;
        controls.update();
    }

    // Smooth camera fly-to interpolation
    if (camAnim && camera && controls) {
        camAnim.progress = Math.min(1.0, camAnim.progress + dt * 2.4);
        // Cubic ease-out matching custom motion choreography
        const k = 1.0 - Math.pow(1.0 - camAnim.progress, 3);
        camera.position.lerpVectors(camAnim.startPos, camAnim.targetPos, k);
        controls.target.lerpVectors(camAnim.startLook, camAnim.targetLook, k);
        if (camAnim.progress >= 1.0) camAnim = null;
    }

    // Smooth physical 3D actuator & control kinematics
    if (latestState) {
        const inp = latestState.inputs || {};
        const act = latestState.actuators || {};

        // 1. Joystick smooth gimbal tilt (±24 deg)
        if (refs.joyPivot) {
            curJoyX += ((inp.joyX || 0) - curJoyX) * Math.min(1, dt * 14);
            curJoyY += ((inp.joyY || 0) - curJoyY) * Math.min(1, dt * 14);
            refs.joyPivot.rotation.z = -curJoyX * 0.42;
            refs.joyPivot.rotation.x = -curJoyY * 0.42;
        }

        // 2. Encoder knob continuous rotation
        if (refs.encKnob) {
            const targetEnc = -(inp.encSteps || 0) * (Math.PI / 10.0);
            curEncRad += (targetEnc - curEncRad) * Math.min(1, dt * 12);
            refs.encKnob.rotation.y = curEncRad;
        }

        // 3. Potentiometer 270-deg rotation
        if (refs.potKnob) {
            const pct = (inp.potPct ?? 42) / 100.0;
            const targetPot = (0.75 * Math.PI) - pct * (1.5 * Math.PI);
            curPotRad += (targetPot - curPotRad) * Math.min(1, dt * 12);
            refs.potKnob.rotation.y = curPotRad;
        }

        // 4. Power Switch slide handle
        if (refs.pwrSlider) {
            const targetX = refs.pwrSliderBaseX + (latestState.powerSwitchOn ? 0.0024 : -0.0002);
            refs.pwrSlider.position.x += (targetX - refs.pwrSlider.position.x) * Math.min(1, dt * 16);
        }

        // 5. Tactile button physical press depression
        const btnStates = {
            up: inp.up, down: inp.down, left: inp.left, right: inp.right,
            boot: inp.boot, reset: inp.reset
        };
        for (const [k, pressed] of Object.entries(btnStates)) {
            const bm = refs.btnMeshes[k];
            if (bm) {
                const targetY = refs.btnBaseY[k] - (pressed ? 0.0012 : 0.0);
                bm.position.y += (targetY - bm.position.y) * Math.min(1, dt * 22);
            }
        }

        // 6. Virtual SG90 Servo Horn angle (0..180 deg)
        if (refs.servoArm) {
            const targetSrv = ((act.servo1 ?? 90) - 90.0) * (Math.PI / 180.0);
            curServoRad += (targetSrv - curServoRad) * Math.min(1, dt * 10);
            refs.servoArm.rotation.y = -curServoRad;
        }

        // 7. Virtual TT DC Motor Wheel continuous spin
        if (refs.motorWheel) {
            const spd = latestState.powered ? (act.motorA || 0) : 0;
            wheelAngle += spd * dt * 11.0;
            refs.motorWheel.rotation.y = wheelAngle;
        }
    }

    // Pulse selection ring beacon
    if (refs.selectionRing && refs.selectionRing.visible) {
        const s = 1.0 + 0.16 * Math.sin(elapsed * 5.0);
        refs.selectionRing.scale.set(s, s, 1);
    }

    renderer.render(scene, camera);
    updateLabelPins();
}

function rebuildLabelPins() {
    if (!labelsLayerEl) return;
    labelsLayerEl.innerHTML = '';
    for (const c of componentCatalog) {
        const btn = document.createElement('button');
        btn.className = 'pin-callout';
        btn.dataset.id = c.id;
        btn.style.setProperty('--zone-col', c.zoneColorHex);
        btn.innerHTML = `<span class="pin-dot"></span><span class="pin-text">${c.refDes}</span>`;
        btn.title = `${c.name} (${c.pinOrAddress})`;
        btn.addEventListener('click', (e) => {
            e.stopPropagation();
            ensureAudio();
            focusComponent(c.id);
            if (dotNetRef) dotNetRef.invokeMethodAsync('On3DComponentClicked', c.id, c.interactiveAction || '').catch(() => {});
        });
        labelsLayerEl.appendChild(btn);
    }
}

const tmpVec = new THREE.Vector3();
function updateLabelPins() {
    if (!labelsLayerEl || !camera || !renderer) return;
    labelsLayerEl.style.display = showLabels ? 'block' : 'none';
    if (!showLabels) return;

    const w = containerEl.clientWidth;
    const h = containerEl.clientHeight;
    const camOnBack = camera.position.y < -0.5;

    for (const el of labelsLayerEl.children) {
        const c = componentCatalog.find(x => x.id === el.dataset.id);
        if (!c) continue;
        if (c.id === 'EXT_ACT' && !showBenchActuators) {
            el.style.opacity = '0';
            el.style.pointerEvents = 'none';
            continue;
        }
        // Only show front labels when viewing top, back label (BT1) when viewing bottom!
        const visibleSide = c.isBackSide ? camOnBack : !camOnBack;
        if (!visibleSide) {
            el.style.opacity = '0';
            el.style.pointerEvents = 'none';
            continue;
        }

        tmpVec.set(c.threeX, c.threeY + 0.35, c.threeZ);
        tmpVec.project(camera);
        if (tmpVec.z > 1.0) {
            el.style.opacity = '0';
            el.style.pointerEvents = 'none';
            continue;
        }
        const sx = (tmpVec.x * 0.5 + 0.5) * w;
        const sy = (-tmpVec.y * 0.5 + 0.5) * h;
        const inView = sx > 12 && sx < w - 12 && sy > 12 && sy < h - 12;
        el.style.opacity = inView ? '1' : '0';
        el.style.pointerEvents = inView ? 'auto' : 'none';
        el.style.transform = `translate3d(${sx.toFixed(1)}px, ${sy.toFixed(1)}px, 0) translate(-50%, -100%)`;
        el.classList.toggle('active', c.id === selectedCompId);
    }
}

export function highlightComponent(compId) {
    selectedCompId = compId;
    const c = componentCatalog.find(x => x.id === compId);
    if (!c || !refs.selectionRing) return;
    refs.selectionRing.position.set(c.threeX, c.isBackSide ? -0.18 : 0.24, c.threeZ);
    refs.selectionRing.material.color.set(c.zoneColorHex);
    refs.selectionRing.visible = true;
}

export function focusComponent(compId) {
    highlightComponent(compId);
    const c = componentCatalog.find(x => x.id === compId);
    if (!c || !camera || !controls) return;
    autoRotate = false;
    const look = new THREE.Vector3(c.threeX, c.threeY * 0.3, c.threeZ);
    const pos = c.isBackSide
        ? new THREE.Vector3(c.threeX, -13.5, c.threeZ + 5.5)
        : new THREE.Vector3(c.threeX + 2.2, 9.8, c.threeZ + 8.6);
    camAnim = {
        startPos: camera.position.clone(),
        targetPos: pos,
        startLook: controls.target.clone(),
        targetLook: look,
        progress: 0
    };
}

export function setCameraPreset(preset) {
    if (!camera || !controls) return;
    autoRotate = false;
    const presets = {
        isometric: { pos: [1.5, 14.8, 15.2], look: [1.0, 0.2, 0.2] },
        front:     { pos: [0.8, 19.2, 0.01], look: [0.8, 0.0, 0.0] },
        back:      { pos: [0.0, -17.2, 0.01], look: [0.0, -0.4, 0.0] },
        sensors:   { pos: [4.8, 9.6, 5.4],   look: [2.5, 0.2, -0.5] },
        actuators: { pos: [7.5, 10.5, 9.5],  look: [4.8, 0.3, 1.8] },
        power:     { pos: [-5.5, 9.6, 5.2],  look: [-3.5, 0.2, -0.8] }
    };
    const p = presets[preset] || presets.isometric;
    camAnim = {
        startPos: camera.position.clone(),
        targetPos: new THREE.Vector3(...p.pos),
        startLook: controls.target.clone(),
        targetLook: new THREE.Vector3(...p.look),
        progress: 0
    };
}

export function setViewOptions(labelsOn, benchOn, spinOn) {
    showLabels = !!labelsOn;
    showBenchActuators = !!benchOn;
    autoRotate = !!spinOn;
    refs.virtualBenchGroup.forEach(o => { o.visible = showBenchActuators; });
}

export function disposeScene() {
    if (rafId) cancelAnimationFrame(rafId);
    rafId = null;
    if (resizeObserver) resizeObserver.disconnect();
    resizeObserver = null;
    if (renderer) renderer.dispose();
    renderer = null;
    scene = null;
    camera = null;
    controls = null;
}
