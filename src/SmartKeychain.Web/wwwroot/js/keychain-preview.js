// Menggambar tiruan layar OLED 128x64 (1-bit) untuk preview di dasbor.
// Animasi kedip mengikuti PROJECT_CONTEXT.md bagian 6.1 (48 -> 24 -> 4 -> 24 -> 48 dalam 120 ms).
// Ukuran mata diperkecil dari spesifikasi (36x48) supaya ada ruang untuk mulut di bawahnya.
(function () {
    "use strict";

    var W = 128;
    var H = 64;
    var PIXEL = [141, 240, 255];
    var EYE_L = { x: 24, y: 6, w: 30, h: 32 };
    var EYE_R = { x: 74, y: 6, w: 30, h: 32 };
    var MOUTH_X = W / 2;
    var MOUTH_Y = 51;
    // Tinggi mata relatif per 24 ms selama satu kedipan
    var BLINK_FRAMES = [1, 0.5, 0.1, 0.5, 1];
    var POLL_MS = 1500;

    // Garis tipis hilang saat gambar diperkecil, jadi ketebalannya ditambah untuk preview mini
    var strokeBoost = 1;

    function lw(width) {
        return width * strokeBoost;
    }

    function roundRect(ctx, x, y, w, h, r) {
        r = Math.min(r, w / 2, h / 2);
        ctx.beginPath();
        ctx.moveTo(x + r, y);
        ctx.arcTo(x + w, y, x + w, y + h, r);
        ctx.arcTo(x + w, y + h, x, y + h, r);
        ctx.arcTo(x, y + h, x, y, r);
        ctx.arcTo(x, y, x + w, y, r);
        ctx.closePath();
        ctx.fill();
    }

    function blinkFactor(t, period) {
        var phase = t % period;
        if (phase >= 120) {
            return 1;
        }
        return BLINK_FRAMES[Math.floor(phase / 24)];
    }

    function drawEye(ctx, eye, factor) {
        var h = Math.max(3, eye.h * factor);
        var y = eye.y + (eye.h - h) / 2;
        roundRect(ctx, eye.x, y, eye.w, h, h < 8 ? 2 : 7);
    }

    // Menghapus sebagian bentuk (dipakai untuk kelopak dan mata tersenyum)
    function carve(ctx, draw) {
        ctx.save();
        ctx.globalCompositeOperation = "destination-out";
        draw();
        ctx.restore();
    }

    function centerOf(eye) {
        return { x: eye.x + eye.w / 2, y: eye.y + eye.h / 2 };
    }

    function drawSpiral(ctx, cx, cy, turn) {
        ctx.beginPath();
        for (var a = 0; a <= Math.PI * 5; a += 0.2) {
            var r = 1.2 + a * 0.85;
            var x = cx + Math.cos(a + turn) * r;
            var y = cy + Math.sin(a + turn) * r;
            if (a === 0) {
                ctx.moveTo(x, y);
            } else {
                ctx.lineTo(x, y);
            }
        }
        ctx.stroke();
    }

    function strokeCurve(ctx, width, x1, y1, cx, cy, x2, y2) {
        ctx.lineWidth = lw(width);
        ctx.lineCap = "round";
        ctx.beginPath();
        ctx.moveTo(x1, y1);
        ctx.quadraticCurveTo(cx, cy, x2, y2);
        ctx.stroke();
    }

    // ---------- Mulut ----------

    var mouths = {
        // Senyum kecil
        Normal: function (ctx) {
            strokeCurve(ctx, 3, MOUTH_X - 7, MOUTH_Y - 2, MOUTH_X, MOUTH_Y + 4, MOUTH_X + 7, MOUTH_Y - 2);
        },
        // Tertawa lebar, mulut terbuka
        Happy: function (ctx) {
            ctx.beginPath();
            ctx.moveTo(MOUTH_X - 12, MOUTH_Y - 5);
            ctx.lineTo(MOUTH_X + 12, MOUTH_Y - 5);
            ctx.quadraticCurveTo(MOUTH_X, MOUTH_Y + 14, MOUTH_X - 12, MOUTH_Y - 5);
            ctx.fill();
        },
        // Menguap pelan: mulut bulat membesar-mengecil
        Sleepy: function (ctx, t) {
            var open = 3.5 + Math.sin(t / 700) * 1.5;
            ctx.beginPath();
            ctx.ellipse(MOUTH_X, MOUTH_Y + 1, 4.5, open, 0, 0, Math.PI * 2);
            ctx.fill();
        },
        // Datar
        Blink: function (ctx) {
            strokeCurve(ctx, 3, MOUTH_X - 6, MOUTH_Y, MOUTH_X, MOUTH_Y, MOUTH_X + 6, MOUTH_Y);
        },
        // Senyum miring
        Wink: function (ctx) {
            strokeCurve(ctx, 3, MOUTH_X - 8, MOUTH_Y, MOUTH_X + 2, MOUTH_Y + 3, MOUTH_X + 9, MOUTH_Y - 4);
        },
        // Bergelombang, ikut goyang
        Dizzy: function (ctx, t) {
            ctx.lineWidth = lw(2.5);
            ctx.lineCap = "round";
            ctx.beginPath();
            for (var x = -12; x <= 12; x += 1) {
                var y = MOUTH_Y + Math.sin((x + 12) / 24 * Math.PI * 3 + t / 200) * 2.5;
                if (x === -12) {
                    ctx.moveTo(MOUTH_X + x, y);
                } else {
                    ctx.lineTo(MOUTH_X + x, y);
                }
            }
            ctx.stroke();
        },
        // Marah: mulut cemberut tajam melengkung ke bawah
        Angry: function (ctx, t) {
            var jitter = Math.round(Math.sin(t / 50));
            strokeCurve(ctx, 3, MOUTH_X - 10, MOUTH_Y + 4 + jitter, MOUTH_X, MOUTH_Y - 5 + jitter, MOUTH_X + 10, MOUTH_Y + 4 + jitter);
        }
    };

    // ---------- Mata ----------

    var eyes = {
        Normal: function (ctx, t) {
            var f = blinkFactor(t, 3200);
            drawEye(ctx, EYE_L, f);
            drawEye(ctx, EYE_R, f);
        },
        Happy: function (ctx, t) {
            var f = blinkFactor(t, 3200);
            [EYE_L, EYE_R].forEach(function (eye) {
                drawEye(ctx, eye, f);
                // Saat mata hampir tertutup (sedang kedip), lewati lengkungan agar terlihat memejam
                if (f > 0.55) {
                    var h = eye.h * f;
                    var top = eye.y + (eye.h - h) / 2;
                    // Bagian bawah mata melengkung ke atas (bulan sabit terbalik)
                    carve(ctx, function () {
                        ctx.beginPath();
                        ctx.ellipse(eye.x + eye.w / 2, top + h + 4, eye.w * 0.75, h * 0.62, 0, 0, Math.PI * 2);
                        ctx.fill();
                    });
                }
            });
        },
        Sleepy: function (ctx, t) {
            // Kelopak turun-naik pelan
            var lid = Math.round(EYE_L.y + EYE_L.h * 0.45 + Math.sin(t / 700) * 2);
            drawEye(ctx, EYE_L, 1);
            drawEye(ctx, EYE_R, 1);
            carve(ctx, function () {
                ctx.fillRect(0, 0, W, lid);
            });
        },
        Blink: function (ctx, t) {
            var f = blinkFactor(t, 900);
            drawEye(ctx, EYE_L, f);
            drawEye(ctx, EYE_R, f);
        },
        Wink: function (ctx, t) {
            drawEye(ctx, EYE_L, blinkFactor(t, 3200));
            var c = centerOf(EYE_R);
            strokeCurve(ctx, 4, EYE_R.x + 3, c.y + 2, c.x, c.y - 8, EYE_R.x + EYE_R.w - 3, c.y + 2);
        },
        Dizzy: function (ctx, t) {
            ctx.lineWidth = lw(2);
            ctx.lineCap = "round";
            var l = centerOf(EYE_L);
            var r = centerOf(EYE_R);
            drawSpiral(ctx, l.x, l.y, t / 450);
            drawSpiral(ctx, r.x, r.y, t / 450 + Math.PI);
        },
        Angry: function (ctx, t) {
            var fa = blinkFactor(t, 2800);
            drawEye(ctx, EYE_L, fa);
            drawEye(ctx, EYE_R, fa);
            if (fa > 0.45) {
                carve(ctx, function () {
                    ctx.beginPath();
                    ctx.moveTo(EYE_L.x + 2, EYE_L.y - 2);
                    ctx.lineTo(EYE_L.x + EYE_L.w + 3, EYE_L.y - 2);
                    ctx.lineTo(EYE_L.x + EYE_L.w + 3, EYE_L.y + 16);
                    ctx.closePath();
                    ctx.fill();

                    ctx.beginPath();
                    ctx.moveTo(EYE_R.x - 3, EYE_R.y - 2);
                    ctx.lineTo(EYE_R.x + EYE_R.w - 2, EYE_R.y - 2);
                    ctx.lineTo(EYE_R.x - 3, EYE_R.y + 16);
                    ctx.closePath();
                    ctx.fill();
                });
            }
        }
    };

    function drawFace(ctx, emotion, t) {
        var key = eyes[emotion] ? emotion : "Normal";
        eyes[key](ctx, t);
        // Mulut digambar setelah mata, supaya tidak ikut terhapus oleh kelopak
        mouths[key](ctx, t);
    }

    // ---------- Jam ----------

    function pad(n) {
        return n < 10 ? "0" + n : String(n);
    }

    function drawClock(ctx, now, animate) {
        var colon = !animate || now.getSeconds() % 2 === 0 ? ":" : " ";
        ctx.textAlign = "center";
        ctx.textBaseline = "alphabetic";
        ctx.font = "bold 30px 'Courier New', monospace";
        ctx.fillText(pad(now.getHours()) + colon + pad(now.getMinutes()), W / 2, 38);
        ctx.font = "bold 10px sans-serif";
        ctx.fillText(now.toLocaleDateString("id-ID", { weekday: "short", day: "numeric", month: "short" }), W / 2, 56);
    }

    // OLED hanya punya piksel nyala atau mati, jadi hasil gambar dibulatkan ke 1-bit
    function toOneBit(ctx, w, h) {
        var img = ctx.getImageData(0, 0, w, h);
        var d = img.data;
        for (var i = 0; i < d.length; i += 4) {
            var on = d[i + 3] > 127;
            d[i] = PIXEL[0];
            d[i + 1] = PIXEL[1];
            d[i + 2] = PIXEL[2];
            d[i + 3] = on ? 255 : 0;
        }
        ctx.putImageData(img, 0, 0);
    }

    function render(canvas, emotion, mode, t, animate) {
        var ctx = canvas.getContext("2d");
        var scale = canvas.width / W;
        strokeBoost = scale < 1 ? 1.4 : 1;
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.setTransform(scale, 0, 0, scale, 0, 0);
        ctx.fillStyle = "#ffffff";
        ctx.strokeStyle = "#ffffff";

        if (mode === "Clock") {
            drawClock(ctx, new Date(), animate);
        } else {
            drawFace(ctx, emotion, t);
        }

        ctx.setTransform(1, 0, 0, 1, 0, 0);
        toOneBit(ctx, canvas.width, canvas.height);
    }

    // ---------- Preview utama ----------

    function setupMainPreview() {
        var oled = document.getElementById("oled");
        var toggle = document.getElementById("motion-toggle");
        if (!oled || !oled.getContext) {
            return null;
        }

        var state = {
            emotion: oled.getAttribute("data-emotion"),
            mode: oled.getAttribute("data-mode")
        };
        var reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        var playing = false;
        var start = performance.now();
        var lastFrame = 0;

        function drawStill() {
            render(oled, state.emotion, state.mode, 0, false);
        }

        function frame(now) {
            if (!playing) {
                return;
            }
            if (now - lastFrame > 33) {
                lastFrame = now;
                render(oled, state.emotion, state.mode, now - start, true);
            }
            window.requestAnimationFrame(frame);
        }

        function setPlaying(value) {
            var wasPlaying = playing;
            playing = value;
            if (toggle) {
                toggle.setAttribute("aria-pressed", value ? "false" : "true");
                toggle.textContent = value ? "Jeda animasi" : "Putar animasi";
            }
            if (playing && !wasPlaying) {
                window.requestAnimationFrame(frame);
            } else if (!playing) {
                drawStill();
            }
        }

        if (toggle) {
            toggle.hidden = false;
            toggle.addEventListener("click", function () {
                setPlaying(!playing);
            });
        }

        // Saat animasi dijeda, jam tetap diperbarui tanpa kedipan titik dua
        window.setInterval(function () {
            if (!playing && state.mode === "Clock") {
                drawStill();
            }
        }, 10000);

        setPlaying(!reduceMotion);

        return {
            update: function (emotion, mode, description) {
                state.emotion = emotion;
                state.mode = mode;
                oled.setAttribute("data-emotion", emotion);
                oled.setAttribute("aria-label", description);
                oled.textContent = description;
                if (!playing) {
                    drawStill();
                }
            }
        };
    }

    function setupMiniFaces() {
        var minis = document.querySelectorAll("canvas.mini-face");
        for (var i = 0; i < minis.length; i++) {
            if (minis[i].getContext) {
                render(minis[i], minis[i].getAttribute("data-emotion"), "Face", 0, false);
            }
        }
    }

    // ---------- Mengikuti ekspresi acak dari server ----------

    function markActiveEmotion(emotion, mode) {
        var buttons = document.querySelectorAll("form.emotion-grid button");
        for (var i = 0; i < buttons.length; i++) {
            var active = mode === "Face" && buttons[i].value === emotion;
            buttons[i].classList.toggle("is-active", active);
            buttons[i].setAttribute("aria-pressed", active ? "true" : "false");
        }
    }

    function setupStatusPolling(preview) {
        var board = document.querySelector(".board");
        var syncStatus = document.getElementById("sync-status");
        var readoutEmotion = document.getElementById("readout-emotion");
        if (!board || !window.fetch) {
            return;
        }

        var initialChangeMode = board.getAttribute("data-change-mode");
        var initialConnected = board.getAttribute("data-connected") === "true";

        // Perlu mengikuti server saat ekspresi diganti acak, atau saat tombol di ESP32 bisa ditekan
        if (initialChangeMode !== "Random" && !initialConnected) {
            return;
        }

        var url = board.getAttribute("data-status-url");
        var initialMode = document.getElementById("oled").getAttribute("data-mode");
        var lastEmotion = document.getElementById("oled").getAttribute("data-emotion");

        function poll() {
            if (document.hidden) {
                return;
            }
            fetch(url, { cache: "no-store", headers: { "Accept": "application/json" } })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error("HTTP " + response.status);
                    }
                    return response.json();
                })
                .then(function (data) {
                    syncStatus.textContent = "";
                    // Mode layar, cara pergantian, atau koneksi berubah dari tempat lain
                    // (misalnya tombol di ESP32 ditekan): muat ulang halaman
                    if (data.changeMode !== initialChangeMode
                        || data.mode !== initialMode
                        || data.connected !== initialConnected) {
                        window.location.reload();
                        return;
                    }
                    if (data.emotion !== lastEmotion) {
                        lastEmotion = data.emotion;
                        if (preview) {
                            preview.update(data.emotion, data.mode, data.previewDescription);
                        }
                        readoutEmotion.textContent = data.emotionLabel;
                        markActiveEmotion(data.emotion, data.mode);
                    }
                })
                .catch(function () {
                    syncStatus.textContent = "Gagal mengambil ekspresi terbaru dari aplikasi. Mencoba lagi.";
                });
        }

        window.setInterval(poll, POLL_MS);
    }

    // ---------- Form ----------

    // Tombol yang diklik langsung tampak tertekan selagi halaman memuat ulang
    function setupSubmitFeedback() {
        var forms = document.querySelectorAll("form.segmented, form.emotion-grid, form.change-form, form.connect-form");
        for (var i = 0; i < forms.length; i++) {
            forms[i].addEventListener("submit", function (event) {
                var button = event.submitter;
                this.setAttribute("aria-busy", "true");
                if (button) {
                    button.classList.add("is-sending");
                }
            });
        }
    }

    // Saat mode acak aktif, mengganti jeda langsung disimpan tanpa perlu klik tombol lagi
    function setupIntervalAutoApply() {
        var form = document.getElementById("change-form");
        var select = document.getElementById("intervalSeconds");
        if (!form || !select || !form.requestSubmit) {
            return;
        }
        select.addEventListener("change", function () {
            var active = form.querySelector("button[aria-pressed='true']");
            if (active && active.value === "Random") {
                form.requestSubmit(active);
            }
        });
    }

    var preview = setupMainPreview();
    setupMiniFaces();
    setupStatusPolling(preview);
    setupSubmitFeedback();
    setupIntervalAutoApply();
})();
