// ==================== CỤM 1: TRẠNG THÁI GIAO DIỆN & TIỆN ÍCH ====================
const state = {
    selectedMovie: null,
    selectedShowtime: null,
    seats: [],          // Danh sách ghế gốc tải từ API GET /api/showtimes/{id}/seats
    selectedSeatIds: [] // Mảng các SeatId khách đang tích chọn trên màn hình
};

// Định dạng tiền VNĐ (VD: 95000 -> "95.000 đ")
function formatMoney(amount) {
    return Number(amount).toLocaleString("vi-VN") + " đ";
}

// Định dạng ngày giờ từ chuỗi ISO của C# DateTime (VD: "2026-12-10T19:30:00" -> "19:30 - 10/12/2026")
function formatDateTime(isoString) {
    const d = new Date(isoString);
    return d.toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" }) +
        " - " + d.toLocaleDateString("vi-VN");
}

// Hiện thanh thông báo xanh/đỏ ở đầu trang (tự ẩn sau 4 giây)
function showAlert(message, type = "success") {
    const box = document.getElementById("alert-box");
    box.className = `alert alert-${type} position-fixed top-0 end-0 m-3 shadow-lg`;
    box.style.zIndex = "2000";
    box.textContent = message;
    box.classList.remove("d-none");

    setTimeout(() => {
        box.classList.add("d-none");
    }, 5000);
}

// ==================== CỤM 2: TRẠM GỌI API DÙNG CHUNG (FETCH + JWT) ====================
async function apiFetch(url, options = {}) {
    const token = localStorage.getItem("mb_token");

    // Mặc định báo cho ASP.NET Core biết body gửi lên là JSON ([FromBody])
    const headers = {
        "Content-Type": "application/json",
        ...(options.headers || {})
    };

    // Nếu đã đăng nhập -> tự động đính kèm thẻ bài vào Header Authorization
    if (token) {
        headers["Authorization"] = `Bearer ${token}`;
    }

    const response = await fetch(url, {
        ...options,
        headers
    });

    // Đọc dạng text trước rồi mới parse JSON (tránh sập khi Middleware .NET trả 401/403 rỗng body)
    const rawText = await response.text();
    const data = rawText ? JSON.parse(rawText) : null;

    if (!response.ok) {
        // Nếu Token hết hạn (ClockSkew = Zero trong Program.cs) ở các API khác ngoài login
        if (response.status === 401 && !url.includes("/api/auth/login")) {
            logout(false);
            throw new Error("Phiên đăng nhập đã hết hạn hoặc bạn chưa đăng nhập. Vui lòng đăng nhập lại!");
        }

        // Ưu tiên lấy đúng câu { message = ex.Message } từ Controller C# ném về
        const errorMsg = (data && data.message) ? data.message : `Lỗi HTTP ${response.status}`;
        throw new Error(errorMsg);
    }

    return data;
}


// ==================== CỤM 3: XÁC THỰC JWT (LOGIN / REGISTER / LOGOUT) ====================
function saveAuthSession(authData) {
    localStorage.setItem("mb_token", authData.token);
    localStorage.setItem("mb_user", JSON.stringify({
        userId: authData.userId,
        fullName: authData.fullName,
        email: authData.email,
        role: authData.role
    }));
    updateAuthUI();
}

function logout(notify = true) {
    localStorage.removeItem("mb_token");
    localStorage.removeItem("mb_user");
    updateAuthUI();
    if (notify) {
        showAlert("Đã đăng xuất tài khoản.", "info");
    }
}

function updateAuthUI() {
    const token = localStorage.getItem("mb_token");
    const userJson = localStorage.getItem("mb_user");
    const navGuest = document.getElementById("nav-guest");
    const navUser = document.getElementById("nav-user");
    const greeting = document.getElementById("user-greeting");

    if (token && userJson) {
        const user = JSON.parse(userJson);
        navGuest.classList.add("d-none");
        navUser.classList.remove("d-none");
        greeting.textContent = `Xin chào, ${user.fullName} [${user.role}]`;
    } else {
        navGuest.classList.remove("d-none");
        navUser.classList.add("d-none");
        greeting.textContent = "";
    }
}

function showAuthError(msg) {
    const errBox = document.getElementById("auth-error");
    errBox.textContent = msg;
    errBox.classList.remove("d-none");
}

function clearAuthError() {
    const errBox = document.getElementById("auth-error");
    errBox.textContent = "";
    errBox.classList.add("d-none");
}

// ==================== CỤM 4: DANH SÁCH PHIM & SUẤT CHIẾU ====================

// Ảnh dự phòng nội bộ (SVG) nếu PosterUrl trong DB là link mẫu bị lỗi 404
const FALLBACK_POSTER = "data:image/svg+xml;utf8," + encodeURIComponent(
    `<svg xmlns="http://www.w3.org/2000/svg" width="400" height="600" viewBox="0 0 400 600">
        <rect width="100%" height="100%" fill="#1e2229"/>
        <text x="50%" y="50%" fill="#ffc107" font-family="Arial" font-size="26" text-anchor="middle">🎬 MovieBooking</text>
    </svg>`
);

// Chống lỗi vỡ giao diện / XSS nếu tên phim chứa ký tự đặc biệt (<, >, ")
function escapeHtml(str) {
    return String(str ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;");
}

// 1. Tải toàn bộ phim đang chiếu: GET /api/movies
async function loadMovies() {
    const container = document.getElementById("movies-list");

    try {
        const movies = await apiFetch("/api/movies");

        if (!movies || movies.length === 0) {
            container.innerHTML = `<p class="text-secondary">Chưa có phim nào trong DB. Hãy dùng tài khoản Admin tạo phim trên Swagger!</p>`;
            return;
        }

        // Khớp chính xác với MovieDto.cs (id, title, genre, durationMinutes, ageRating, posterUrl)
        container.innerHTML = movies.map(m => `
            <div class="col-12 col-sm-6 col-md-4 col-lg-3">
                <div class="card movie-card h-100 text-light">
                    <img src="${escapeHtml(m.posterUrl || FALLBACK_POSTER)}"
                         onerror="this.onerror=null; this.src='${FALLBACK_POSTER}';"
                         class="card-img-top movie-poster"
                         alt="${escapeHtml(m.title)}" />
                    <div class="card-body d-flex flex-column">
                        <div class="d-flex justify-content-between align-items-start mb-2">
                            <span class="badge bg-warning text-dark">${escapeHtml(m.ageRating || "P")}</span>
                            <small class="text-secondary">⏱️ ${m.durationMinutes} phút</small>
                        </div>
                        <h6 class="card-title fw-bold text-warning mb-1">${escapeHtml(m.title)}</h6>
                        <p class="text-secondary small mb-3">${escapeHtml(m.genre)}</p>
                        <button class="btn btn-outline-warning btn-sm mt-auto fw-semibold btn-select-movie"
                                data-movie-id="${m.id}">
                            🎟️ Xem Suất Chiếu
                        </button>
                    </div>
                </div>
            </div>
        `).join("");

        // Gắn sự kiện click cho từng nút "Xem Suất Chiếu"
        container.querySelectorAll(".btn-select-movie").forEach(btn => {
            btn.addEventListener("click", () => {
                const movieId = Number(btn.dataset.movieId);
                const movie = movies.find(x => x.id === movieId);
                if (movie) selectMovie(movie);
            });
        });
    } catch (err) {
        container.innerHTML = `<div class="alert alert-danger">Không tải được danh sách phim: ${escapeHtml(err.message)}</div>`;
    }
}

// 2. Khi bấm chọn 1 phim -> Tải suất chiếu: GET /api/showtimes?movieId={id}
async function selectMovie(movie) {
    state.selectedMovie = movie;
    state.selectedShowtime = null;

    // Ẩn sơ đồ ghế cũ đi vì khách vừa đổi sang phim khác
    document.getElementById("seatmap-section").classList.add("d-none");

    const section = document.getElementById("showtimes-section");
    const titleEl = document.getElementById("selected-movie-title");
    const listEl = document.getElementById("showtimes-list");

    titleEl.textContent = movie.title;
    listEl.innerHTML = `<span class="text-secondary small">Đang tải suất chiếu...</span>`;
    section.classList.remove("d-none");

    try {
        // Khớp với [FromQuery] int? movieId trong ShowtimesController
        const showtimes = await apiFetch(`/api/showtimes?movieId=${movie.id}`);

        if (!showtimes || showtimes.length === 0) {
            listEl.innerHTML = `<span class="text-secondary">Phim này hiện chưa có lịch chiếu.</span>`;
            return;
        }

        const now = new Date();

        // Khớp với ShowtimeDto.cs (id, cinemaName, roomName, startTime, basePrice)
        listEl.innerHTML = showtimes.map(st => {
            const isPast = new Date(st.startTime) <= now;
            return `
                <button class="btn ${isPast ? "btn-outline-secondary" : "btn-outline-info"} text-start p-2 btn-select-showtime"
                        data-showtime-id="${st.id}">
                    <div class="fw-bold">${formatDateTime(st.startTime)} ${isPast ? "(Đã qua)" : ""}</div>
                    <div class="small">${escapeHtml(st.cinemaName)} • ${escapeHtml(st.roomName)}</div>
                    <div class="small text-warning">Giá từ: ${formatMoney(st.basePrice)}</div>
                </button>
            `;
        }).join("");

        listEl.querySelectorAll(".btn-select-showtime").forEach(btn => {
            btn.addEventListener("click", () => {
                // Đổi màu nút suất chiếu đang được chọn
                listEl.querySelectorAll(".btn-select-showtime").forEach(b => b.classList.remove("active"));
                btn.classList.add("active");

                const stId = Number(btn.dataset.showtimeId);
                const st = showtimes.find(x => x.id === stId);
                if (st) selectShowtime(st);
            });
        });

        // Tự động cuộn mượt màn hình xuống khung suất chiếu
        section.scrollIntoView({ behavior: "smooth", block: "nearest" });
    } catch (err) {
        showAlert(err.message, "danger");
    }
}

// ==================== CỤM 5: VẼ SƠ ĐỒ GHẾ & CHỐT ĐẶT VÉ ====================

// 1. Khi khách bấm chọn 1 khung giờ chiếu
async function selectShowtime(showtime) {
    state.selectedShowtime = showtime;

    const infoEl = document.getElementById("selected-showtime-info");
    infoEl.textContent = `${showtime.cinemaName} • ${showtime.roomName} • Khởi chiếu: ${formatDateTime(showtime.startTime)}`;

    const section = document.getElementById("seatmap-section");
    section.classList.remove("d-none");

    await loadSeatMap(showtime.id);
    section.scrollIntoView({ behavior: "smooth", block: "start" });
}

// 2. Tải danh sách ghế của suất chiếu: GET /api/showtimes/{id}/seats
async function loadSeatMap(showtimeId) {
    const gridEl = document.getElementById("seat-grid");
    gridEl.innerHTML = `<span class="text-secondary">Đang tải sơ đồ ghế...</span>`;

    state.selectedSeatIds = []; // Reset danh sách ghế đang tích chọn

    try {
        // Khớp với ShowtimeSeatDto.cs: seatId, seatCode, rowLabel, columnNumber, seatType, price, isBooked
        state.seats = await apiFetch(`/api/showtimes/${showtimeId}/seats`);
        renderSeatGrid();
        updateBookingSummary();
    } catch (err) {
        gridEl.innerHTML = `<div class="alert alert-danger">${escapeHtml(err.message)}</div>`;
    }
}

// 3. Gom nhóm ghế theo từng hàng (A, B, C...) và tô màu 4 trạng thái
function renderSeatGrid() {
    const gridEl = document.getElementById("seat-grid");

    if (!state.seats || state.seats.length === 0) {
        gridEl.innerHTML = `<span class="text-secondary">Phòng chiếu này chưa có ghế.</span>`;
        return;
    }

    // Gom các ghế có cùng rowLabel vào chung 1 hàng (dùng Map để giữ nguyên thứ tự A -> Z từ Backend)
    const rowsMap = new Map();
    for (const seat of state.seats) {
        if (!rowsMap.has(seat.rowLabel)) {
            rowsMap.set(seat.rowLabel, []);
        }
        rowsMap.get(seat.rowLabel).push(seat);
    }

    let html = "";
    for (const [rowLabel, rowSeats] of rowsMap.entries()) {
        const buttonsHtml = rowSeats.map(seat => {
            const isSelected = state.selectedSeatIds.includes(seat.seatId);

            // Quyết định màu ghế theo thứ tự ưu tiên: Đã đặt -> Đang chọn -> VIP -> Thường
            let seatClass = seat.seatType === "VIP" ? "seat-vip" : "seat-standard";
            if (isSelected) seatClass = "seat-selected";
            if (seat.isBooked) seatClass = "seat-booked";

            return `
                <button type="button"
                        class="seat-btn ${seatClass}"
                        data-seat-id="${seat.seatId}"
                        title="Ghế ${escapeHtml(seat.seatCode)} (${escapeHtml(seat.seatType)}) - ${formatMoney(seat.price)}"
                        ${seat.isBooked ? "disabled" : ""}>
                    ${escapeHtml(seat.seatCode)}
                </button>
            `;
        }).join("");

        html += `
            <div class="d-flex align-items-center mb-1">
                <span class="text-secondary fw-bold me-2" style="width: 22px;">${escapeHtml(rowLabel)}</span>
                <div class="d-flex">${buttonsHtml}</div>
            </div>
        `;
    }

    gridEl.innerHTML = html;

    // Bắt sự kiện tích / bỏ tích cho các ghế còn trống
    gridEl.querySelectorAll(".seat-btn:not([disabled])").forEach(btn => {
        btn.addEventListener("click", () => {
            const seatId = Number(btn.dataset.seatId);
            toggleSeat(seatId);
        });
    });
}

// 4. Đảo trạng thái chọn / bỏ chọn 1 ghế trên RAM
function toggleSeat(seatId) {
    const index = state.selectedSeatIds.indexOf(seatId);
    if (index === -1) {
        state.selectedSeatIds.push(seatId); // Chưa có thì thêm vào
    } else {
        state.selectedSeatIds.splice(index, 1); // Có rồi thì gỡ ra
    }

    renderSeatGrid();
    updateBookingSummary();
}

// 5. Cập nhật thanh hiển thị ghế đang chọn & tổng tiền tạm tính
function updateBookingSummary() {
    const seatsTextEl = document.getElementById("selected-seats-text");
    const totalPriceEl = document.getElementById("total-price-text");
    const confirmBtn = document.getElementById("btn-confirm-booking");

    const chosenSeats = state.seats.filter(s => state.selectedSeatIds.includes(s.seatId));

    if (chosenSeats.length === 0) {
        seatsTextEl.textContent = "Chưa chọn";
        totalPriceEl.textContent = "0 đ";
        confirmBtn.disabled = true;
        return;
    }

    seatsTextEl.textContent = chosenSeats.map(s => `${s.seatCode} (${s.seatType})`).join(", ");
    const tempTotal = chosenSeats.reduce((sum, s) => sum + s.price, 0);
    totalPriceEl.textContent = formatMoney(tempTotal);
    confirmBtn.disabled = false;
}

// 6. Gửi yêu cầu chốt vé lên Server: POST /api/bookings
async function confirmBooking() {
    if (!state.selectedShowtime || state.selectedSeatIds.length === 0) return;

    // Kiểm tra đăng nhập trước: nếu chưa có JWT thì mở luôn Modal Đăng nhập mà vẫn giữ nguyên ghế vừa chọn!
    if (!localStorage.getItem("mb_token")) {
        showAlert("Vui lòng đăng nhập để đặt vé! Ghế bạn chọn vẫn đang được giữ trên màn hình.", "warning");
        new bootstrap.Modal(document.getElementById("authModal")).show();
        return;
    }

    const confirmBtn = document.getElementById("btn-confirm-booking");
    confirmBtn.disabled = true; // Khóa nút ngay lập tức chống khách bấm đúp 2 lần liên tiếp

    try {
        // Chỉ gửi đúng ShowtimeId và SeatIds (khớp CreateBookingDto.cs - KHÔNG gửi tiền, KHÔNG gửi UserId)
        const payload = {
            showtimeId: state.selectedShowtime.id,
            seatIds: state.selectedSeatIds
        };

        const booking = await apiFetch("/api/bookings", {
            method: "POST",
            body: JSON.stringify(payload)
        });

        showAlert(
            `🎉 Đặt vé thành công! Mã vé: ${booking.bookingCode} — Tổng thanh toán: ${formatMoney(booking.totalAmount)}`,
            "success"
        );

        // Tải lại sơ đồ ghế ngay để các ghế vừa đặt chuyển sang màu Đỏ (Đã đặt)
        await loadSeatMap(state.selectedShowtime.id);
    } catch (err) {
        showAlert(err.message, "danger");
        // Nếu bị lỗi 409 Conflict (ghế vừa bị người khác nhanh tay đặt mất), tải lại sơ đồ ghế để cập nhật màu đỏ mới nhất
        await loadSeatMap(state.selectedShowtime.id);
    }
}

// ==================== CỤM 6: LỊCH SỬ VÉ CỦA TÔI & HỦY VÉ ====================

// 1. Mở hộp thoại và tải danh sách vé của chính chủ Token
async function openMyBookingsModal() {
    if (!localStorage.getItem("mb_token")) {
        showAlert("Vui lòng đăng nhập để xem lịch sử đặt vé!", "warning");
        return;
    }

    bootstrap.Modal.getOrCreateInstance(document.getElementById("myBookingsModal")).show();
    await loadMyBookings();
}

// 2. Gọi API GET /api/bookings/my-bookings (tự rút UserId từ JWT trên Server)
async function loadMyBookings() {
    const listEl = document.getElementById("my-bookings-list");
    listEl.innerHTML = `<p class="text-secondary">Đang tải danh sách vé...</p>`;

    try {
        // Khớp với BookingDto.cs: id, bookingCode, movieTitle, cinemaName, roomName, showtimeStart, bookingDate, totalAmount, status, seats
        const bookings = await apiFetch("/api/bookings/my-bookings");

        if (!bookings || bookings.length === 0) {
            listEl.innerHTML = `<p class="text-secondary mb-0">Bạn chưa có đơn đặt vé nào.</p>`;
            return;
        }

        listEl.innerHTML = bookings.map(b => {
            const isCancelled = b.status === "Cancelled";
            const statusBadge = isCancelled
                ? `<span class="badge bg-secondary">Đã hủy</span>`
                : `<span class="badge bg-success">Đã xác nhận</span>`;

            // Khi hủy vé, BookingService xóa BookingDetails để nhả Unique Index dưới SQL Server -> mảng seats sẽ rỗng
            const seatText = (b.seats && b.seats.length > 0)
                ? b.seats.map(s => `${escapeHtml(s.seatCode)} (${escapeHtml(s.seatType)})`).join(", ")
                : `<em class="text-secondary">Đã giải phóng ghế</em>`;

            return `
                <div class="card bg-black text-light border-secondary mb-3">
                    <div class="card-body">
                        <div class="d-flex justify-content-between align-items-center mb-2">
                            <span class="fw-bold text-warning">Mã vé: ${escapeHtml(b.bookingCode)}</span>
                            ${statusBadge}
                        </div>
                        <h6 class="fw-bold text-info mb-1">${escapeHtml(b.movieTitle)}</h6>
                        <div class="small text-secondary mb-1">
                            📍 ${escapeHtml(b.cinemaName)} • ${escapeHtml(b.roomName)}
                        </div>
                        <div class="small mb-1">
                            🕒 Suất chiếu: <strong>${formatDateTime(b.showtimeStart)}</strong>
                        </div>
                        <div class="small mb-2">
                            💺 Ghế: <span class="text-warning">${seatText}</span>
                        </div>
                        <div class="d-flex justify-content-between align-items-center border-top border-secondary pt-2 mt-2">
                            <div>
                                <small class="text-secondary">Ngày đặt: ${formatDateTime(b.bookingDate)}</small><br/>
                                <strong class="text-success">Tổng tiền: ${formatMoney(b.totalAmount)}</strong>
                            </div>
                            ${!isCancelled ? `
                                <button type="button"
                                        class="btn btn-outline-danger btn-sm btn-cancel-booking"
                                        data-booking-id="${b.id}"
                                        data-booking-code="${escapeHtml(b.bookingCode)}">
                                    ❌ Hủy vé
                                </button>
                            ` : ""}
                        </div>
                    </div>
                </div>
            `;
        }).join("");

        // Gắn sự kiện click cho các nút "Hủy vé"
        listEl.querySelectorAll(".btn-cancel-booking").forEach(btn => {
            btn.addEventListener("click", () => {
                const id = Number(btn.dataset.bookingId);
                const code = btn.dataset.bookingCode;
                cancelBooking(id, code, btn);
            });
        });
    } catch (err) {
        listEl.innerHTML = `<div class="alert alert-danger">${escapeHtml(err.message)}</div>`;
    }
}

// 3. Gọi API PUT /api/bookings/{id}/cancel
async function cancelBooking(bookingId, bookingCode, btnElement) {
    if (!confirm(`Bạn có chắc chắn muốn hủy đơn vé ${bookingCode} không?`)) {
        return;
    }

    btnElement.disabled = true;

    try {
        const res = await apiFetch(`/api/bookings/${bookingId}/cancel`, {
            method: "PUT"
        });

        showAlert(res.message || "Hủy đặt vé thành công.", "info");

        // Cập nhật lại danh sách vé ngay trong Modal
        await loadMyBookings();

        // ĐỒNG BỘ TỨC THÌ: Nếu bên dưới màn hình đang mở sơ đồ ghế, vẽ lại luôn để ghế vừa hủy sáng trống trở lại!
        if (state.selectedShowtime) {
            await loadSeatMap(state.selectedShowtime.id);
        }
    } catch (err) {
        btnElement.disabled = false;
        showAlert(err.message, "danger");
    }
}


// Khởi chạy khi trang HTML vừa tải xong
document.addEventListener("DOMContentLoaded", () => {
    updateAuthUI();
    loadMovies(); // <--- THÊM DÒNG NÀY ĐỂ TỰ TẢI PHIM KHI MỞ WEB

    // 1. Sự kiện Submit Form Đăng nhập -> POST /api/auth/login
    document.getElementById("login-form").addEventListener("submit", async (e) => {
        e.preventDefault(); // Chặn hành vi reload lại cả trang của thẻ <form>
        clearAuthError();

        const payload = {
            email: document.getElementById("login-email").value.trim(),
            password: document.getElementById("login-password").value
        };

        try {
            const result = await apiFetch("/api/auth/login", {
                method: "POST",
                body: JSON.stringify(payload)
            });

            saveAuthSession(result);
            document.getElementById("login-form").reset();
            bootstrap.Modal.getInstance(document.getElementById("authModal"))?.hide();
            showAlert(`Đăng nhập thành công! Chào mừng ${result.fullName}.`, "success");
        } catch (err) {
            showAuthError(err.message);
        }
    });

    // 2. Sự kiện Submit Form Đăng ký -> POST /api/auth/register
    document.getElementById("register-form").addEventListener("submit", async (e) => {
        e.preventDefault();
        clearAuthError();

        const payload = {
            fullName: document.getElementById("reg-fullname").value.trim(),
            email: document.getElementById("reg-email").value.trim(),
            password: document.getElementById("reg-password").value
        };

        try {
            const result = await apiFetch("/api/auth/register", {
                method: "POST",
                body: JSON.stringify(payload)
            });

            saveAuthSession(result);
            document.getElementById("register-form").reset();
            bootstrap.Modal.getInstance(document.getElementById("authModal"))?.hide();
            showAlert(`Đăng ký thành công! Đã tự động đăng nhập cho ${result.fullName}.`, "success");
        } catch (err) {
            showAuthError(err.message);
        }
    });

    // 3. Sự kiện bấm nút Đăng xuất
    document.getElementById("btn-logout").addEventListener("click", () => {
        logout(true);
    });

    // 4. Sự kiện bấm nút Xác nhận đặt vé
    document.getElementById("btn-confirm-booking").addEventListener("click", confirmBooking);

    // 5. Sự kiện bấm nút "Vé của tôi" trên thanh Navbar
    document.getElementById("btn-my-bookings").addEventListener("click", openMyBookingsModal);
});