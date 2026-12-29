// Menggambar tiruan layar OLED 128x64 (1-bit) yang dinamis untuk preview di aplikasi mobile.
// Sinkron dengan EyeRenderer.h di ESP32: lirikan alami, pantulan senang, Zzz mengantuk,
// orbit pusing, dan ekspresi marah (alis V + getar + urat marah).
(function () {
    "use strict";

    var W = 128;
    var H = 64;
    var PIXEL = [141, 240, 255];
    var EYE_L = { x: 24, y: 6, w: 30, h: 32 };
    var EYE_R = { x: 74, y: 6, w: 30, h: 32 };
    var MOUTH_X = W / 2;
    var MOUTH_Y = 51;
    var BLINK_FRAMES = [1, 0.5, 0.1, 0.5, 1];
    var strokeBoost = 1;

    function lw(width) {
        return width * strokeBoost;
    }

    function smoothstep(u) {
        if (u <= 0) return 0;
        if (u >= 1) return 1;
        return u * u * (3 - 2 * u);
    }

    function computeNormalGaze(t, animate) {
        if (!animate) {
            return { dx: 0, dy: 0 };
        }
        var wayX = [0, 6, 0, -6, 4, 0];
        var wayY = [0, -1, 0, 1, -2.5, 0];
        var stepMs = 1200;
        var moveMs = 260;
        var total = stepMs * 6;
        var phase = t % total;
        var idx = Math.floor(phase / stepMs);
        var prev = (idx + 5) % 6;
        var inStep = phase % stepMs;
        var u = smoothstep(inStep / moveMs);
        return {
            dx: Math.round(wayX[prev] + (wayX[idx] - wayX[prev]) * u),
            dy: Math.round(wayY[prev] + (wayY[idx] - wayY[prev]) * u + Math.sin(t / 1100) * 0.8)
        };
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

    function doubleBlinkFactor(t, period) {
        var cycle = Math.floor(t / period);
        var phase = t % period;
        if (phase < 120) return blinkFactor(phase, period);
        if ((cycle % 2 === 1) && phase >= 210 && phase < 330) {
            return blinkFactor(phase - 210, period);
        }
        return 1;
    }

    function drawEye(ctx, eye, factor, dx, dy) {
        var h = Math.max(3, eye.h * factor);
        var y = eye.y + (eye.h - h) / 2 + (dy || 0);
        roundRect(ctx, eye.x + (dx || 0), y, eye.w, h, h < 8 ? 2 : 7);
    }

    function carve(ctx, draw) {
        ctx.save();
        ctx.globalCompositeOperation = "destination-out";
        draw();
        ctx.restore();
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

    function drawHappySparkles(ctx, t, animate, dx, dy) {
        var lx = 13 + dx, rx = 114 + dx, py = 36 + dy;
        if (animate && (Math.floor(t / 320) % 2 === 1)) {
            ctx.fillRect(lx, py, 1.5, 1.5);
            ctx.fillRect(rx, py, 1.5, 1.5);
            return;
        }
        ctx.fillRect(lx - 2, py, 5, 1.2);
        ctx.fillRect(lx, py - 2, 1.2, 5);
        ctx.fillRect(rx - 2, py, 5, 1.2);
        ctx.fillRect(rx, py - 2, 1.2, 5);
    }

    function drawMiniZ(ctx, x, y, size) {
        if (y < 1 || y + size > 62) return;
        ctx.lineWidth = lw(1.3);
        ctx.lineCap = "square";
        ctx.beginPath();
        ctx.moveTo(x, y);
        ctx.lineTo(x + size, y);
        ctx.lineTo(x, y + size);
        ctx.lineTo(x + size, y + size);
        ctx.stroke();
    }

    function drawSleepyZzz(ctx, t, animate) {
        var cycle = animate ? ((t / 1800) % 1) : 0.35;
        var zx1 = 109 + Math.round(Math.sin(cycle * Math.PI * 2) * 2);
        var zy1 = 18 - Math.round(cycle * 12);
        drawMiniZ(ctx, zx1, zy1, 5);

        var cycle2 = animate ? ((cycle + 0.5) % 1) : 0.78;
        var zx2 = 116 + Math.round(Math.cos(cycle2 * Math.PI * 2) * 2);
        var zy2 = 16 - Math.round(cycle2 * 11);
        drawMiniZ(ctx, zx2, zy2, 4);
    }

    function drawAngerVein(ctx, t, animate) {
        if (animate && (Math.floor(t / 220) % 2 === 1)) return;
        var cx = 115, cy = 10;
        ctx.fillRect(cx - 5, cy - 2, 3, 1.3);
        ctx.fillRect(cx - 2, cy - 5, 1.3, 4);

        ctx.fillRect(cx + 2, cy - 2, 3, 1.3);
        ctx.fillRect(cx + 2, cy - 5, 1.3, 4);

        ctx.fillRect(cx - 5, cy + 2, 3, 1.3);
        ctx.fillRect(cx - 2, cy + 2, 1.3, 4);

        ctx.fillRect(cx + 2, cy + 2, 3, 1.3);
        ctx.fillRect(cx + 2, cy + 2, 1.3, 4);
    }

    var mouths = {
        Normal: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            strokeCurve(ctx, 3, mx - 7, my - 2, mx, my + 4, mx + 7, my - 2);
        },
        Happy: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            var drop = animate ? (13 + Math.abs(Math.sin(t / 280)) * 2.5) : 14;
            ctx.beginPath();
            ctx.moveTo(mx - 12, my - 5);
            ctx.lineTo(mx + 12, my - 5);
            ctx.quadraticCurveTo(mx, my + drop, mx - 12, my - 5);
            ctx.fill();
        },
        Sleepy: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            var open = 3.5 + (animate ? Math.sin(t / 700) * 1.5 : 0);
            ctx.beginPath();
            ctx.ellipse(mx, my + 1, 4.5, open, 0, 0, Math.PI * 2);
            ctx.fill();
        },
        Blink: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            strokeCurve(ctx, 3, mx - 6, my, mx, my, mx + 6, my);
        },
        Wink: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            strokeCurve(ctx, 3, mx - 8, my, mx + 2, my + 3, mx + 9, my - 4);
        },
        Dizzy: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            ctx.lineWidth = lw(2.5);
            ctx.lineCap = "round";
            ctx.beginPath();
            for (var x = -12; x <= 12; x += 1) {
                var y = my + Math.sin((x + 12) / 24 * Math.PI * 3 + t / 200) * 2.5;
                if (x === -12) {
                    ctx.moveTo(mx + x, y);
                } else {
                    ctx.lineTo(mx + x, y);
                }
            }
            ctx.stroke();
        },
        Angry: function (ctx, t, animate, dx, dy) {
            var mx = MOUTH_X + dx, my = MOUTH_Y + dy;
            var jitter = animate ? Math.round(Math.sin(t / 50)) : 0;
            strokeCurve(ctx, 3, mx - 10, my + 4 + jitter, mx, my - 5 + jitter, mx + 10, my + 4 + jitter);
        }
    };

    function drawFace(ctx, emotion, t, animate) {
        var key = mouths[emotion] ? emotion : "Normal";
        var dx = 0, dy = 0;

        if (key === "Normal") {
            var g = computeNormalGaze(t, animate);
            dx = g.dx;
            dy = g.dy;
            var f = doubleBlinkFactor(t, 3400);
            drawEye(ctx, EYE_L, f, dx, dy);
            drawEye(ctx, EYE_R, f, dx, dy);
        } else if (key === "Happy") {
            dy = animate ? -Math.round(Math.abs(Math.sin(t / 280)) * 3) : 0;
            dx = animate ? Math.round(Math.sin(t / 560) * 2) : 0;
            var fh = blinkFactor(t, 3400);
            [EYE_L, EYE_R].forEach(function (eye) {
                drawEye(ctx, eye, fh, dx, dy);
                if (fh > 0.55) {
                    var h = eye.h * fh;
                    var top = eye.y + (eye.h - h) / 2 + dy;
                    carve(ctx, function () {
                        ctx.beginPath();
                        ctx.ellipse(eye.x + dx + eye.w / 2, top + h + 4, eye.w * 0.75, h * 0.62, 0, 0, Math.PI * 2);
                        ctx.fill();
                    });
                }
            });
            drawHappySparkles(ctx, t, animate, dx, dy);
        } else if (key === "Sleepy") {
            dy = animate ? Math.round(Math.sin(t / 900) * 1.8 + 1) : 1;
            dx = animate ? Math.round(Math.sin(t / 1400) * 1.5) : 0;
            var lid = Math.round(EYE_L.y + dy + EYE_L.h * 0.48 + (animate ? Math.sin(t / 700) * 2.4 : 0));
            drawEye(ctx, EYE_L, 1, dx, dy);
            drawEye(ctx, EYE_R, 1, dx, dy);
            carve(ctx, function () {
                ctx.fillRect(0, 0, W, lid);
            });
            drawSleepyZzz(ctx, t, animate);
        } else if (key === "Blink") {
            dx = animate ? Math.round(Math.sin(t / 450) * 3) : 0;
            var fb = blinkFactor(t, 900);
            drawEye(ctx, EYE_L, fb, dx, 0);
            drawEye(ctx, EYE_R, fb, dx, 0);
        } else if (key === "Wink") {
            dy = animate ? Math.round(Math.sin(t / 420) * 1.5) : 0;
            dx = animate ? Math.round(Math.sin(t / 840) * 2) : 0;
            drawEye(ctx, EYE_L, blinkFactor(t, 3200), dx, dy);
            var cx = EYE_R.x + dx + EYE_R.w / 2;
            var cy = EYE_R.y + dy + EYE_R.h / 2;
            strokeCurve(ctx, 4, EYE_R.x + dx + 3, cy + 2, cx, cy - 8, EYE_R.x + dx + EYE_R.w - 3, cy + 2);
        } else if (key === "Dizzy") {
            dx = animate ? Math.round(Math.cos(t / 220) * 3) : 0;
            dy = animate ? Math.round(Math.sin(t / 220) * 2) : 0;
            ctx.lineWidth = lw(2);
            ctx.lineCap = "round";
            drawSpiral(ctx, EYE_L.x + dx + EYE_L.w / 2, EYE_L.y + dy + EYE_L.h / 2, t / 420);
            drawSpiral(ctx, EYE_R.x + dx + EYE_R.w / 2, EYE_R.y + dy + EYE_R.h / 2, -t / 420 + Math.PI);
        } else if (key === "Angry") {
            dx = animate ? Math.round(Math.sin(t / 45) * 1.8) : 0;
            dy = animate ? Math.round(Math.cos(t / 60) * 1.2) : 0;
            var fa = blinkFactor(t, 2800);
            drawEye(ctx, EYE_L, fa, dx, dy);
            drawEye(ctx, EYE_R, fa, dx, dy);
            if (fa > 0.45) {
                carve(ctx, function () {
                    var lx = EYE_L.x + dx, ly = EYE_L.y + dy;
                    ctx.beginPath();
                    ctx.moveTo(lx + 2, ly - 2);
                    ctx.lineTo(lx + EYE_L.w + 3, ly - 2);
                    ctx.lineTo(lx + EYE_L.w + 3, ly + 16);
                    ctx.closePath();
                    ctx.fill();

                    var rx = EYE_R.x + dx, ry = EYE_R.y + dy;
                    ctx.beginPath();
                    ctx.moveTo(rx - 3, ry - 2);
                    ctx.lineTo(rx + EYE_R.w - 2, ry - 2);
                    ctx.lineTo(rx - 3, ry + 16);
                    ctx.closePath();
                    ctx.fill();
                });
            }
            drawAngerVein(ctx, t, animate);
        }

        mouths[key](ctx, t, animate, Math.round(dx / 2), Math.round(dy / 2));
    }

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

    function drawImageBitmap(ctx, bitmapBytes) {
        if (!bitmapBytes || bitmapBytes.length < 1024) {
            ctx.textAlign = "center";
            ctx.textBaseline = "alphabetic";
            ctx.font = "bold 11px sans-serif";
            ctx.fillText("Belum ada gambar", W / 2, 28);
            ctx.font = "10px sans-serif";
            ctx.fillText("Pilih galeri / kamera", W / 2, 44);
            return;
        }

        for (var y = 0; y < H; y++) {
            var rowOffset = y * 16;
            for (var x = 0; x < W; x++) {
                var byteVal = bitmapBytes[rowOffset + (x >> 3)];
                if ((byteVal & (0x80 >> (x & 7))) !== 0) {
                    ctx.fillRect(x, y, 1, 1);
                }
            }
        }
    }

    function drawLowBattery(ctx, percent, t) {
        var blinkOn = Math.floor(t / 500) % 2 === 0;
        var bx = 36, by = 8, bw = 52, bh = 26;
        ctx.lineWidth = 2;
        ctx.strokeRect(bx + 1, by + 1, bw - 2, bh - 2);
        ctx.fillRect(bx + bw, by + 7, 4, 12);
        if (blinkOn) {
            ctx.fillRect(bx + 4, by + 4, 8, bh - 8);
            ctx.textAlign = "center";
            ctx.textBaseline = "alphabetic";
            ctx.font = "bold 14px sans-serif";
            ctx.fillText("!", bx + 30, by + 19);
        }
        ctx.textAlign = "center";
        ctx.textBaseline = "alphabetic";
        ctx.font = "bold 12px monospace";
        ctx.fillText(percent !== null && percent >= 0 ? ("LOWBAT " + percent + "%") : "LOWBAT", W / 2, 49);
        ctx.font = "9px sans-serif";
        ctx.fillText("Segera isi daya", W / 2, 61);
    }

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

    var state = {
        emotion: "Normal",
        mode: "Face",
        customBitmap: null,
        lowBattery: false,
        batteryPercent: null,
        playing: true,
        initialized: false,
        rafId: 0,
        clockTimerId: 0,
        start: performance.now(),
        lastFrame: 0
    };

    function render(canvas, emotion, mode, t, animate) {
        var ctx = canvas.getContext("2d");
        if (!ctx) return;
        var scale = canvas.width / W;
        strokeBoost = scale < 1 ? 1.4 : 1;
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.setTransform(scale, 0, 0, scale, 0, 0);
        ctx.fillStyle = "#ffffff";
        ctx.strokeStyle = "#ffffff";

        if (state.lowBattery && canvas.id === "oled") {
            drawLowBattery(ctx, state.batteryPercent, animate ? t : 0);
        } else if (mode === "Clock") {
            drawClock(ctx, new Date(), animate);
        } else if (mode === "Image") {
            drawImageBitmap(ctx, state.customBitmap);
        } else {
            drawFace(ctx, emotion, t, animate);
        }

        ctx.setTransform(1, 0, 0, 1, 0, 0);
        toOneBit(ctx, canvas.width, canvas.height);
    }

    function getMainCanvas() {
        return document.getElementById("oled");
    }

    function drawStill() {
        var oled = getMainCanvas();
        if (oled) {
            render(oled, state.emotion, state.mode, 0, false);
        }
    }

    function frame(now) {
        if (!state.playing) {
            state.rafId = 0;
            return;
        }
        var oled = getMainCanvas();
        if (oled && now - state.lastFrame > 33) {
            state.lastFrame = now;
            render(oled, state.emotion, state.mode, now - state.start, true);
        }
        state.rafId = window.requestAnimationFrame(frame);
    }

    function startLoop() {
        if (state.playing && !state.rafId) {
            state.rafId = window.requestAnimationFrame(frame);
        }
    }

    function stopLoop() {
        if (state.rafId) {
            window.cancelAnimationFrame(state.rafId);
            state.rafId = 0;
        }
    }

    function renderMiniFaces() {
        var minis = document.querySelectorAll("canvas.mini-face");
        for (var i = 0; i < minis.length; i++) {
            var emotion = minis[i].getAttribute("data-emotion");
            render(minis[i], emotion, "Face", 0, false);
        }
    }

    window.smartKeychainPreview = {
        init: function (emotion, mode) {
            state.emotion = emotion || "Normal";
            state.mode = mode || "Face";
            if (!state.initialized) {
                var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
                state.playing = !reduceMotion;
                state.clockTimerId = window.setInterval(function () {
                    if (!state.playing && state.mode === "Clock") {
                        drawStill();
                    }
                }, 10000);
                state.initialized = true;
            }
            renderMiniFaces();
            if (state.playing) {
                startLoop();
            } else {
                drawStill();
            }
            return state.playing;
        },
        update: function (emotion, mode, playing, lowBattery, batteryPercent) {
            var changedEmotion = state.emotion !== (emotion || "Normal");
            state.emotion = emotion || "Normal";
            state.mode = mode || "Face";
            if (changedEmotion) {
                state.start = performance.now();
            }
            state.lowBattery = !!lowBattery;
            state.batteryPercent = (batteryPercent === null || batteryPercent === undefined) ? null : batteryPercent;
            var shouldPlay = !!playing || state.lowBattery;
            if (shouldPlay !== state.playing) {
                state.playing = shouldPlay;
                if (state.playing) {
                    startLoop();
                } else {
                    stopLoop();
                }
            }
            renderMiniFaces();
            if (!state.playing || state.mode === "Image" || state.lowBattery) {
                drawStill();
            }
        },
        setCustomImage: function (bytesArray) {
            state.customBitmap = bytesArray && bytesArray.length >= 1024 ? bytesArray : null;
            drawStill();
        },
        setPlaying: function (playing) {
            state.playing = !!playing;
            if (state.playing) {
                startLoop();
            } else {
                stopLoop();
                drawStill();
            }
            return state.playing;
        }
    };
})();
