window.The Household Au PairGeo = {
    getDetailedLocation: function () {
        return new Promise((resolve, reject) => {
            if (!navigator.geolocation) {
                reject("Location is not supported by your browser.");
                return;
            }

            navigator.geolocation.getCurrentPosition(
                async (position) => {
                    const lat = position.coords.latitude;
                    const lon = position.coords.longitude;

                    try {
                        const controller = new AbortController();
                        const timer = setTimeout(() => controller.abort(), 4000);
                        const osmResponse = await fetch(
                            `https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${lat}&lon=${lon}&addressdetails=1`,
                            { signal: controller.signal }
                        );
                        clearTimeout(timer);

                        if (osmResponse.ok) {
                            const osmData = await osmResponse.json();
                            const addr = osmData.address || {};
                            const streetPart = [addr.house_number, addr.road].filter(Boolean).join(" ");
                            const suburbPart = addr.suburb || addr.neighbourhood || addr.quarter || addr.residential || "";
                            const cityPart = addr.city || addr.town || addr.village || addr.municipality || "";
                            const postcodePart = addr.postcode || "";

                            const detailed = [streetPart, suburbPart, cityPart, postcodePart]
                                .filter(Boolean)
                                .join(", ");

                            if (detailed) {
                                resolve({ address: detailed, latitude: lat, longitude: lon });
                                return;
                            }
                        }
                    } catch {
                        // Fall through to BigDataCloud
                    }

                    try {
                        const response = await fetch(
                            `https://api.bigdatacloud.net/data/reverse-geocode-client?latitude=${lat}&longitude=${lon}&localityLanguage=en`
                        );
                        const data = await response.json();
                        const area = data.locality || data.suburb || "";
                        const city = data.city || data.principalSubdivision || "";
                        const postcode = data.postcode || "";
                        const formatted = [area, city, postcode].filter(Boolean).join(", ");

                        resolve({
                            address: formatted || `${lat.toFixed(5)}, ${lon.toFixed(5)}`,
                            latitude: lat,
                            longitude: lon
                        });
                    } catch {
                        resolve({
                            address: `${lat.toFixed(5)}, ${lon.toFixed(5)}`,
                            latitude: lat,
                            longitude: lon
                        });
                    }
                },
                (error) => {
                    if (error.code === error.PERMISSION_DENIED) {
                        reject("Location access was denied. Please enter your street, suburb, and city manually.");
                    } else {
                        reject("Could not detect precise location right now. Please enter your full address manually.");
                    }
                },
                { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }
            );
        });
    },

    getNearbyLocation: async function () {
        const result = await window.The Household Au PairGeo.getDetailedLocation();
        return result.address;
    },

    geocodeAddress: async function (addressText) {
        if (!addressText || !addressText.trim()) return null;
        try {
            const controller = new AbortController();
            const timer = setTimeout(() => controller.abort(), 4000);
            const url = `https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&q=${encodeURIComponent(addressText.trim())}`;
            const res = await fetch(url, { signal: controller.signal });
            clearTimeout(timer);

            if (!res.ok) return null;
            const list = await res.json();
            if (list && list.length > 0) {
                return {
                    latitude: parseFloat(list[0].lat),
                    longitude: parseFloat(list[0].lon)
                };
            }
        } catch {
            // Ignore geocode failure
        }
        return null;
    },

    calculateDistanceKm: async function (addr1, lat1, lon1, addr2, lat2, lon2) {
        let p1 = (lat1 !== null && lon1 !== null) ? { latitude: lat1, longitude: lon1 } : await window.The Household Au PairGeo.geocodeAddress(addr1);
        let p2 = (lat2 !== null && lon2 !== null) ? { latitude: lat2, longitude: lon2 } : await window.The Household Au PairGeo.geocodeAddress(addr2);

        if (!p1 || !p2) {
            return -1;
        }

        const toRad = (deg) => deg * (Math.PI / 180);
        const R = 6371;
        const dLat = toRad(p2.latitude - p1.latitude);
        const dLon = toRad(p2.longitude - p1.longitude);
        const a =
            Math.sin(dLat / 2) * Math.sin(dLat / 2) +
            Math.cos(toRad(p1.latitude)) * Math.cos(toRad(p2.latitude)) *
            Math.sin(dLon / 2) * Math.sin(dLon / 2);
        const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
        const straightKm = R * c;

        return Math.round(straightKm * 1.2 * 10) / 10;
    }
};

// Global Smooth Scroll & Highlight for All Status / Error Banners
(function () {
    let lastSignature = "";
    let lastScrollTimestamp = 0;

    function injectHighlightStyle() {
        if (document.getElementById("nw-scroll-highlight-style")) return;
        const style = document.createElement("style");
        style.id = "nw-scroll-highlight-style";
        style.textContent = `
            @keyframes nwMessagePulse {
                0%   { box-shadow: 0 0 0 0 rgba(15, 118, 110, 0.45); transform: scale(1); }
                40%  { box-shadow: 0 0 0 8px rgba(15, 118, 110, 0.15); transform: scale(1.01); }
                100% { box-shadow: 0 0 0 0 rgba(15, 118, 110, 0); transform: scale(1); }
            }
            .nw-message-pulse {
                animation: nwMessagePulse 0.85s ease-out;
            }
        `;
        document.head.appendChild(style);
    }

    function revealElement(el) {
        if (!el) return;
        const text = (el.innerText || "").trim();
        if (!text) return;

        const now = Date.now();
        if (text === lastSignature && now - lastScrollTimestamp < 450) {
            return;
        }
        lastSignature = text;
        lastScrollTimestamp = now;

        injectHighlightStyle();

        const rect = el.getBoundingClientRect();
        const isOutsideViewport = rect.top < 75 || rect.bottom > window.innerHeight - 30;

        if (isOutsideViewport) {
            el.scrollIntoView({ behavior: "smooth", block: "center" });
        }

        el.classList.remove("nw-message-pulse");
        void el.offsetWidth;
        el.classList.add("nw-message-pulse");
    }

    window.The Household Au PairScrollToMessage = function (elementId) {
        let target = elementId ? document.getElementById(elementId) : null;
        if (!target) {
            target = document.querySelector(
                ".alert-success, .alert-danger, .alert-info, .alert-warning, .alert-error, [data-status-message]"
            );
        }
        if (target) {
            revealElement(target);
        } else {
            window.scrollTo({ top: 0, behavior: "smooth" });
        }
    };

    const MESSAGE_SELECTOR = ".alert, .alert-error, .alert-success, .badge.bg-success, [data-status-message]";

    function startMessageObserver() {
        if (!document.body) return;

        const observer = new MutationObserver((mutations) => {
            for (const mutation of mutations) {
                if (mutation.type === "childList") {
                    for (const node of mutation.addedNodes) {
                        if (node.nodeType !== Node.ELEMENT_NODE) continue;
                        if (node.matches && node.matches(MESSAGE_SELECTOR)) {
                            requestAnimationFrame(() => revealElement(node));
                            return;
                        }
                        if (node.querySelector) {
                            const nested = node.querySelector(MESSAGE_SELECTOR);
                            if (nested) {
                                requestAnimationFrame(() => revealElement(nested));
                                return;
                            }
                        }
                    }
                } else if (mutation.type === "characterData") {
                    const parentEl = mutation.target.parentElement?.closest(MESSAGE_SELECTOR);
                    if (parentEl) {
                        requestAnimationFrame(() => revealElement(parentEl));
                        return;
                    }
                }
            }
        });

        observer.observe(document.body, {
            childList: true,
            subtree: true,
            characterData: true
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", startMessageObserver);
    } else {
        startMessageObserver();
    }
})();