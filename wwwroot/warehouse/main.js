// Lấy THREE, GLTFLoader, OrbitControls từ window
const THREE = window.THREE;
const GLTFLoader = window.GLTFLoader;
const OrbitControls = window.OrbitControls;

let scene, camera, renderer, raycaster, mouse, controls;
let lastHighlighted = null;

// Cấu hình màu sắc trạng thái (Bạn có thể chỉnh mã màu ở đây)
const COLORS = {
    EMPTY: 0xff4d4d,   // Đỏ (Hết hàng: = 0)
    LOW: 0xffa500,     // Cam (Sắp hết: < 30)
    FULL: 0x66ff66,    // Xanh (Còn nhiều: >= 30)
    DEFAULT: 0xcccccc  // Xám (Không có dữ liệu trong DB)
};

init();
animate();

function init() {
    // 1. SETUP CƠ BẢN
    scene = new THREE.Scene();
    scene.background = new THREE.Color(0xf0f0f0);

    camera = new THREE.PerspectiveCamera(60, window.innerWidth / window.innerHeight, 0.1, 500);
    camera.position.set(20, 20, 20);

    renderer = new THREE.WebGLRenderer({ antialias: true });
    renderer.setSize(window.innerWidth, window.innerHeight);
    document.body.appendChild(renderer.domElement);

    controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;

    raycaster = new THREE.Raycaster();
    mouse = new THREE.Vector2();

    const light = new THREE.DirectionalLight(0xffffff, 1.2);
    light.position.set(10, 20, 10);
    scene.add(light);
    scene.add(new THREE.AmbientLight(0xffffff, 0.5));

    // 2. LOAD MÔ HÌNH VÀ DỮ LIỆU THẬT
    const loader = new GLTFLoader();
    loader.load("/warehouse/scene.glb", (gltf) => {
        const model = gltf.scene;
        scene.add(model);

        // Sau khi model tải xong, gọi hàm lấy dữ liệu thật
        fetchRealDataAndColor(model);
    });

    // 3. EVENTS
    window.addEventListener("resize", onWindowResize);
    window.addEventListener("mousemove", onHover);
    window.addEventListener("click", onClick);
}

// ===============================
// HÀM QUAN TRỌNG: GỌI API & TÔ MÀU
// ===============================
function fetchRealDataAndColor(model) {
    console.log("🚀 Bắt đầu gọi API lấy dữ liệu kho...");

    fetch('/api/warehouse/map')
        .then(res => res.json())
        .then(data => {
            console.log(`✅ API trả về ${data.length} vị trí.`);

            // Map dữ liệu: Chuyển đổi để tìm kiếm nhanh, đồng thời xóa khoảng trắng thừa
            const positionMap = {};
            data.forEach(item => {
                // Đảm bảo mã viết hoa và xóa khoảng trắng để khớp với 3D
                const cleanCode = item.code.trim().toUpperCase();
                positionMap[cleanCode] = item.quantity;
            });

            let matchCount = 0;

            // Duyệt model 3D
            model.traverse((obj) => {
                if (obj.isMesh && /^[A-D]/.test(obj.name)) {

                    // Chuẩn hóa tên 3D để so sánh
                    const objName = obj.name.trim().toUpperCase();

                    // Clone vật liệu để tô màu riêng
                    obj.material = obj.material.clone();

                    // Tắt màu gốc của vật liệu đi để màu Emissive hiển thị rõ nhất trên Texture
                    obj.userData.originalEmissive = obj.material.emissive.clone();
                    obj.userData.originalColor = obj.material.color.clone(); // Lưu màu gốc

                    // Lấy số lượng
                    let realQty = 0;
                    let found = false;

                    if (positionMap[objName] !== undefined) {
                        realQty = positionMap[objName];
                        found = true;
                        matchCount++;
                    }

                    // Lưu dữ liệu vào khối 3D
                    obj.userData.quantity = realQty;

                    // Tính màu
                    const colorHex = getStatusColor(realQty);
                    obj.userData.hoverColor = new THREE.Color(colorHex);

                    // Debug: Kiểm tra thử vài thùng xem có dữ liệu vào không
                    if (objName === "A51" || objName === "A11") {
                        console.log(`🔍 Check ${objName}: Found=${found}, Qty=${realQty}, Color=${colorHex.toString(16)}`);
                    }
                }
            });

            console.log(`🎉 Đã khớp dữ liệu cho ${matchCount} khối 3D.`);
            if (matchCount === 0) {
                console.warn("⚠️ CẢNH BÁO: Không khớp được khối 3D nào! Hãy kiểm tra lại tên trong Blender và Database.");
            }
        })
        .catch(err => console.error("❌ Lỗi tải dữ liệu kho:", err));
}

// Hàm logic chọn màu
function getStatusColor(qty) {
    if (qty === 0) return COLORS.EMPTY; // 0 = Đỏ
    if (qty < 30) return COLORS.LOW;    // < 30 = Cam
    return COLORS.FULL;                 // >= 30 = Xanh
}

// ===============================
// EVENT HANDLERS
// ===============================
function onWindowResize() {
    camera.aspect = window.innerWidth / window.innerHeight;
    camera.updateProjectionMatrix();
    renderer.setSize(window.innerWidth, window.innerHeight);
}

function onHover(event) {
    mouse.x = (event.clientX / window.innerWidth) * 2 - 1;
    mouse.y = -(event.clientY / window.innerHeight) * 2 + 1;

    raycaster.setFromCamera(mouse, camera);
    const intersects = raycaster.intersectObjects(scene.children, true);

    if (intersects.length > 0) {
        const obj = intersects[0].object;

        // Reset vật thể cũ
        if (lastHighlighted && lastHighlighted !== obj) {
            // Tắt phát sáng (trở về đen hoặc màu gốc)
            lastHighlighted.material.emissive.setHex(0x000000);
            lastHighlighted.material.color.copy(lastHighlighted.userData.originalColor);
        }

        // Logic Highlight mới
        if (/^[A-D]/.test(obj.name)) {

            // Dùng EMISSIVE (Phát sáng) thay vì COLOR
            // Emissive sẽ làm vật thể rực sáng lên, bất chấp có texture hay không
            if (obj.userData.hoverColor) {
                obj.material.emissive.copy(obj.userData.hoverColor);
                obj.material.emissiveIntensity = 0.8; // Độ mạnh của ánh sáng (0-1)

                // Mẹo: Làm tối màu nền một chút để ánh sáng nổi bật hơn
                obj.material.color.setHex(0xaaaaaa);
            } else {
                // Nếu chưa load xong data thì hiện màu xám
                obj.material.emissive.setHex(0x555555);
            }

            lastHighlighted = obj;
        }
    } else {
        if (lastHighlighted) {
            lastHighlighted.material.emissive.setHex(0x000000); // Tắt đèn
            lastHighlighted.material.color.copy(lastHighlighted.userData.originalColor); // Trả màu gốc
            lastHighlighted = null;
        }
    }
}

function onClick(event) {
    mouse.x = (event.clientX / window.innerWidth) * 2 - 1;
    mouse.y = -(event.clientY / window.innerHeight) * 2 + 1;
    raycaster.setFromCamera(mouse, camera);
    const intersects = raycaster.intersectObjects(scene.children, true);

    if (intersects.length > 0) {
        const obj = intersects[0].object;
        if (/^[A-D]/.test(obj.name)) {
            showInfo(obj.name);
            focusCamera(obj);
        }
    }
}

function showInfo(code) {
    const box = document.getElementById("infoBox");
    if (!box) return;

    box.innerHTML = "Đang tải dữ liệu...";
    box.style.display = "block";

    // API này lấy chi tiết sản phẩm (Giữ nguyên)
    fetch(`/api/warehouse/position/${code}`)
        .then(res => res.json())
        .then(data => {
            const p = data.product;
            box.innerHTML = `
                <h3>📦 Vị trí: ${data.positionCode}</h3>
                <div class="info-section-title">Sản phẩm</div>
                <div class="info-line"><b>Tên:</b> ${p?.name ?? "Trống"}</div>
                <div class="info-line"><b>SKU:</b> ${p?.sku ?? "-"}</div>
                <div class="info-line"><b>Số lượng:</b> ${data.quantity}</div>
                <div class="info-line"><b>Trạng thái:</b> ${data.quantity > 0 ? "Có hàng" : "Hết hàng"}</div>
            `;
        })
        .catch(err => {
            box.innerHTML = "<b style='color:red'>Lỗi tải chi tiết!</b>";
        });
}

function focusCamera(obj) {
    const box = new THREE.Box3().setFromObject(obj);
    const center = box.getCenter(new THREE.Vector3());
    controls.target.copy(center);
    controls.update();
}

function animate() {
    requestAnimationFrame(animate);
    controls.update();
    renderer.render(scene, camera);
}