// Safe GitHub Releases asset hydrator & bilingual (zh-TW / en-US) controller
const REPO_OWNER = "museagt";
const REPO_NAME = "DeskMetrics";
const ALLOWED_DOWNLOAD_PREFIX = `https://github.com/${REPO_OWNER}/${REPO_NAME}/releases/download/`;

const TRANSLATIONS = {
  "zh-TW": {
    _title: "DeskMetrics — Windows 11 輕量桌面系統資源浮動小工具",
    _desc: "對齊 Windows 資源監視器的輕量級桌面系統資源 Widget，即時顯示 CPU、磁碟、網路與記憶體，支援釘選最上層、貼齊桌面與系統深淺主題。",
    "nav.features": "特色功能",
    "nav.controls": "操作手勢",
    "nav.security": "安全與驗證",
    "nav.faq": "常見問題",
    "nav.github": "GitHub",
    "hero.badge": "Windows 11 / 10 x64 • 免管理員權限",
    "hero.title": "把即時系統資源監視器，直接釘選在桌面上",
    "hero.subtitle": "單一極輕量執行檔、零外部相依。即時追蹤 CPU、磁碟、網路與記憶體，自由切換「釘選最上層不被遮蔽」或「貼齊桌面防 Win+D 縮小」。",
    "cta.msiTitle": "下載安裝版 (.msi)",
    "cta.msiSub": "WiX Per-User • 免 UAC",
    "cta.zipTitle": "下載可攜版 (.zip)",
    "cta.zipSub": "免安裝 • 解壓即用",
    "cta.checksums": "查看 SHA256SUMS.txt 與建置來源證明",
    "cta.requirements": ".NET Framework 4.8（Windows 內建）",
    "preview.dark": "深色波形圖",
    "preview.compact": "精簡數值",
    "preview.light": "淺色主題",
    "preview.zoom": "點擊放大檢視",
    "features.heading": "核心功能",
    "feat1.title": "對齊 Windows 資源監視器",
    "feat1.desc": "CPU 使用率採用 % Processor Utility 與最大頻率 %，磁碟以 100% - Idle 換算啟用時間，數值與系統監視器一致。",
    "feat2.title": "4 大資源自由勾選顯示",
    "feat2.desc": "CPU、磁碟、網路、記憶體可單獨開關；配有 4 段 LED 動態小圖示與自動縮放雙線示波器波形圖。",
    "feat3.title": "釘選最上層 / 貼齊桌面",
    "feat3.desc": "一鍵切換 HWND_TOPMOST 永遠浮於最前不被遮住，或貼附桌面宿主層並攔截 Win+D 保持可見。",
    "feat4.title": "8 向邊框自由縮放",
    "feat4.desc": "上、下、左、右四邊與四角皆可拖曳調整尺寸；波形圖模式列高會隨視窗高度等比例自動延展。",
    "feat5.title": "跟隨系統深淺主題 & 透明度",
    "feat5.desc": "即時偵測 Windows 11 AppsUseLightTheme 自動切換深淺色外觀，並支援 30%–100% 不透明度微調。",
    "feat6.title": "極低資源耗用",
    "feat6.desc": "凍結畫筆、精簡模式跳過波形複製、30 秒介面卡快取與非同步效能計數器初始化，實測平均 CPU 耗用低於 0.1%。",
    "controls.heading": "快速操作一覽",
    "ctrl1.text": "切換「釘選最上層 / 貼齊桌面」",
    "ctrl2.text": "切換「波形圖模式 / 精簡數值模式」",
    "ctrl3.key": "右鍵選單",
    "ctrl3.text": "快速勾選 4 項指標、不透明度、滑鼠穿透與開機啟動",
    "ctrl4.key": "系統匣",
    "ctrl4.text": "解除滑鼠穿透鎖定、重設右上角位置、開啟設定",
    "security.heading": "安全與透明建置",
    "sec1.title": "100% 本機執行・零遙測",
    "sec1.desc": "完全無網路遙測、不上傳任何系統或個人資料；所有設定與錯誤紀錄僅儲存於本機 %AppData%\\DeskMetrics。",
    "sec2.title": "公開 CI 與建置來源證明",
    "sec2.desc": "所有官方 .msi 與 .zip 皆透過 GitHub Actions 自動編譯，並隨附 SHA256SUMS.txt 與 Build Provenance Attestation。",
    "sec3.title": "系統安全強化",
    "sec3.desc": "以標準使用者權限 (asInvoker) 執行、強制載入 System32 P/Invoke 防止 DLL 劫持，並具備單一執行個體與設定檔大小上限防護。",
    "faq.heading": "常見問題",
    "faq1.q": "為什麼開啟「滑鼠穿透鎖定」後點不到小工具？該如何解除？",
    "faq1.a": "開啟滑鼠穿透（WS_EX_TRANSPARENT）是為了避免操作其他視窗時誤觸。只需在 Windows 右下角系統匣找到 DeskMetrics 圖示按右鍵，取消勾選「滑鼠穿透鎖定」即可恢復操作。",
    "faq2.q": "需要安裝管理員權限或額外 .NET 執行檔嗎？",
    "faq2.a": "不需要。Windows 10 / 11 已內建 .NET Framework 4.8，且 MSI 安裝檔採用 Per-User 範圍安裝至個人目錄，不會跳出 UAC 系統管理員提示。",
    "faq3.q": "下載時看到 Microsoft Defender SmartScreen 提示怎麼辦？",
    "faq3.a": "新發布的獨立開源程式在累積足夠下載信譽前可能會出現提醒。建議核對 Release 頁面附帶的 SHA256SUMS.txt 雜湊值，或直接使用 Build.bat 從 GitHub 公開原始碼自行編譯。",
    "footer.copy": "DeskMetrics • 以 MIT 授權條款開源釋出"
  },
  "en-US": {
    _title: "DeskMetrics — Lightweight Windows 11 Desktop System Resource Widget",
    _desc: "A lightweight Windows 11 desktop telemetry widget aligned with Windows Resource Monitor for CPU, Disk, Network & Memory, with Always-on-Top pinning and OS-aware Light/Dark themes.",
    "nav.features": "Features",
    "nav.controls": "Controls",
    "nav.security": "Security",
    "nav.faq": "FAQ",
    "nav.github": "GitHub",
    "hero.badge": "Windows 11 / 10 x64 • No Admin Required",
    "hero.title": "Pin Live System Telemetry Right on Your Desktop",
    "hero.subtitle": "Single lightweight executable with zero external dependencies. Monitor CPU, Disk, Network, and Memory in real time—pinned above every window or docked cleanly to your desktop.",
    "cta.msiTitle": "Download Installer (.msi)",
    "cta.msiSub": "WiX Per-User • No UAC",
    "cta.zipTitle": "Download Portable (.zip)",
    "cta.zipSub": "Extract & Run",
    "cta.checksums": "View SHA256SUMS.txt & Build Provenance",
    "cta.requirements": ".NET Framework 4.8 (Built into Windows)",
    "preview.dark": "Dark Graph",
    "preview.compact": "Compact",
    "preview.light": "Light Theme",
    "preview.zoom": "Click to enlarge",
    "features.heading": "Core Features",
    "feat1.title": "Aligned with Resource Monitor",
    "feat1.desc": "Uses % Processor Utility, % of Maximum Frequency, and 100% - Disk Idle Time so readings match Windows Resource Monitor.",
    "feat2.title": "4 Selectable Live Metrics",
    "feat2.desc": "Toggle CPU, Disk, Network, and Memory independently, complete with 4-segment LED meter icons and auto-scaling dual-line graphs.",
    "feat3.title": "Pin Always-on-Top or Dock",
    "feat3.desc": "Switch between HWND_TOPMOST (never covered) and desktop-docked layer (resists Win+D minimize) in one click.",
    "feat4.title": "8-Way Edge & Corner Resize",
    "feat4.desc": "Drag any edge or corner to resize smoothly; graph rows scale proportionally with window height.",
    "feat5.title": "OS-Aware Theme & Opacity",
    "feat5.desc": "Automatically tracks Windows 11 AppsUseLightTheme to switch Light/Dark surfaces, with a 30%–100% opacity slider.",
    "feat6.title": "Ultra-Low Overhead",
    "feat6.desc": "Frozen WPF brushes, zero graph allocation in Compact mode, 30s adapter caching, and async counter init (~0.08% avg CPU).",
    "controls.heading": "Quick Controls",
    "ctrl1.text": "Toggle Always-on-Top Pin / Dock to Desktop",
    "ctrl2.text": "Toggle Oscilloscope Graph / Compact Numeric Mode",
    "ctrl3.key": "Right-Click",
    "ctrl3.text": "Toggle 4 metrics, opacity presets, click-through lock & auto-start",
    "ctrl4.key": "System Tray",
    "ctrl4.text": "Unlock click-through, reset top-right position & open settings",
    "security.heading": "Security & Provenance",
    "sec1.title": "100% Local • Zero Telemetry",
    "sec1.desc": "Zero analytics or network telemetry. Preferences and diagnostics stay strictly local under %AppData%\\DeskMetrics.",
    "sec2.title": "Public CI & Provenance Attestation",
    "sec2.desc": "Official .msi and .zip releases are built via GitHub Actions with SHA256SUMS.txt and GitHub Build Provenance Attestation.",
    "sec3.title": "Hardened Windows Runtime",
    "sec3.desc": "Runs as standard user (asInvoker), pins System32 P/Invoke DLL search paths, and enforces single-instance & config size caps.",
    "faq.heading": "Frequently Asked Questions",
    "faq1.q": "Why can't I click the widget after enabling Click-Through Lock?",
    "faq1.a": "Click-through lock (WS_EX_TRANSPARENT) prevents accidental clicks while working. Right-click the DeskMetrics icon in the Windows system tray and uncheck Click-Through Lock anytime.",
    "faq2.q": "Does it require Administrator privileges or extra runtimes?",
    "faq2.a": "No. Windows 10/11 includes .NET Framework 4.8 out of the box, and the Per-User MSI installs to your user profile without a UAC prompt.",
    "faq3.q": "What if Microsoft Defender SmartScreen shows a warning?",
    "faq3.a": "New open-source binaries may trigger SmartScreen until reputation builds. Verify SHA256SUMS.txt from the Releases page or build directly from source using Build.bat.",
    "footer.copy": "DeskMetrics • Released under the MIT License"
  }
};

const PREVIEW_ASSETS = {
  dark: "assets/preview-dark.png",
  compact: "assets/preview-compact.png",
  light: "assets/preview-light.png"
};

let currentLang = "zh-TW";

function applyTranslations(lang) {
  currentLang = TRANSLATIONS[lang] ? lang : "zh-TW";
  const dict = TRANSLATIONS[currentLang];
  document.documentElement.lang = currentLang === "zh-TW" ? "zh-Hant-TW" : "en";
  document.title = dict._title;

  const metaDesc = document.getElementById("metaDesc");
  if (metaDesc) metaDesc.setAttribute("content", dict._desc);

  const nodes = document.querySelectorAll("[data-i18n]");
  for (let i = 0; i < nodes.length; i++) {
    const key = nodes[i].getAttribute("data-i18n");
    if (key && Object.prototype.hasOwnProperty.call(dict, key)) {
      nodes[i].textContent = dict[key];
    }
  }

  const langBtn = document.getElementById("langToggle");
  if (langBtn) {
    langBtn.textContent = currentLang === "zh-TW" ? "English" : "繁體中文";
  }

  try {
    localStorage.setItem("deskmetrics_lang", currentLang);
  } catch (_) {}
}

function setPreviewMode(mode) {
  const src = PREVIEW_ASSETS[mode] || PREVIEW_ASSETS.dark;
  const img = document.getElementById("heroPreviewImg");
  const lbImg = document.getElementById("lightboxImg");
  if (img) img.src = src;
  if (lbImg) lbImg.src = src;

  const tabs = document.querySelectorAll(".preview-tab");
  for (let i = 0; i < tabs.length; i++) {
    const isMatch = tabs[i].getAttribute("data-mode") === mode;
    tabs[i].classList.toggle("active", isMatch);
  }
}

async function hydrateLatestReleaseLinks() {
  const apiUrl = `https://api.github.com/repos/${REPO_OWNER}/${REPO_NAME}/releases/latest`;
  try {
    const res = await fetch(apiUrl, { headers: { Accept: "application/vnd.github+json" } });
    if (!res.ok) return;
    const data = await res.json();

    if (typeof data.tag_name === "string" && /^v\d+\.\d+\.\d+$/.test(data.tag_name)) {
      const badge = document.getElementById("releaseVersionBadge");
      if (badge) badge.textContent = data.tag_name;
    }

    if (!Array.isArray(data.assets)) return;

    const isSafeAssetUrl = (url) => {
      if (typeof url !== "string" || !url.startsWith(ALLOWED_DOWNLOAD_PREFIX)) return false;
      try {
        const parsed = new URL(url);
        return parsed.origin === "https://github.com" &&
          parsed.pathname.startsWith(`/${REPO_OWNER}/${REPO_NAME}/releases/download/`) &&
          !parsed.pathname.includes("..");
      } catch (_) {
        return false;
      }
    };

    const msiAsset = data.assets.find((a) => a && typeof a.name === "string" && a.name.endsWith(".msi") && isSafeAssetUrl(a.browser_download_url));
    const zipAsset = data.assets.find((a) => a && typeof a.name === "string" && a.name.endsWith("-portable.zip") && isSafeAssetUrl(a.browser_download_url));

    if (msiAsset) {
      const msiBtn = document.getElementById("downloadMsiBtn");
      if (msiBtn) msiBtn.href = msiAsset.browser_download_url;
    }
    if (zipAsset) {
      const zipBtn = document.getElementById("downloadZipBtn");
      if (zipBtn) zipBtn.href = zipAsset.browser_download_url;
    }
  } catch (_) {
    // Keep default /releases/latest fallback links on network/rate-limit failure
  }
}

document.addEventListener("DOMContentLoaded", () => {
  let saved = "zh-TW";
  try {
    const stored = localStorage.getItem("deskmetrics_lang");
    if (stored === "en-US" || stored === "zh-TW") saved = stored;
  } catch (_) {}
  applyTranslations(saved);

  const langBtn = document.getElementById("langToggle");
  if (langBtn) {
    langBtn.addEventListener("click", () => {
      applyTranslations(currentLang === "zh-TW" ? "en-US" : "zh-TW");
    });
  }

  const tabs = document.querySelectorAll(".preview-tab");
  for (let i = 0; i < tabs.length; i++) {
    tabs[i].addEventListener("click", () => {
      setPreviewMode(tabs[i].getAttribute("data-mode"));
    });
  }

  const lightbox = document.getElementById("lightbox");
  const zoomBtn = document.getElementById("previewZoomBtn");
  const closeBtn = document.getElementById("lightboxClose");

  if (zoomBtn && lightbox) {
    zoomBtn.addEventListener("click", () => lightbox.classList.remove("hidden"));
  }
  if (closeBtn && lightbox) {
    closeBtn.addEventListener("click", () => lightbox.classList.add("hidden"));
  }
  if (lightbox) {
    lightbox.addEventListener("click", (e) => {
      if (e.target === lightbox) lightbox.classList.add("hidden");
    });
  }
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && lightbox) lightbox.classList.add("hidden");
  });

  hydrateLatestReleaseLinks();
});
