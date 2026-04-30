"use strict";

const fs = require("fs");
const path = require("path");
const child_process = require("child_process");

const CACHE_TTL_MS = 30 * 1000;
const REQUEST_TIMEOUT_MS = 5000;
const ICON_EXTRACTOR_BINARY = path.join(__dirname, "bin", "IconExtractor.exe");

let pluginApi;
const iconCache = new Map();

exports.description = "Extract Windows icons for files and folders using native Windows icon resources.";
exports.version = 2;
exports.apiRequired = 12.97;
exports.frontend_js = "main.js";
exports.frontend_css = "style.css";


exports.init = function init(api) {
    pluginApi = api;
    pluginApi?.log?.("hfs-windows-icons: plugin initialized");
    if (process.platform !== "win32") {
        pluginApi?.log?.("hfs-windows-icons: Windows is required for icon extraction.");
    }
    return {
        onDirEntry,
        unload,
    };
};

function onDirEntry({ entry, node }) {
    if (!entry || !node?.source) return;

    pluginApi?.log?.("hfs-windows-icons: onDirEntry called for", entry.n);

    const fullPath = resolveEntryPath(entry, node.source);
    if (!fullPath) {
        pluginApi?.log?.("hfs-windows-icons: could not resolve path for", entry.n);
        return;
    }

    const cachedIcon = getCachedIcon(fullPath);
    if (cachedIcon) {
        entry.icon = cachedIcon;
        delete entry.hfsDirectoryColor;
        pluginApi?.log?.("hfs-windows-icons: using cached icon for", fullPath);
        return;
    }

    const extractedIcon = extractWindowsIcon(fullPath);
    if (extractedIcon) {
        setCachedIcon(fullPath, extractedIcon);
        entry.icon = extractedIcon;
        delete entry.hfsDirectoryColor;
        pluginApi?.log?.("hfs-windows-icons: extracted and set icon for", fullPath);
    } else {
        pluginApi?.log?.("hfs-windows-icons: failed to extract icon for", fullPath);
    }
}

function unload() {
    iconCache.clear();
}

function resolveEntryPath(entry, folderSource) {
    if (typeof entry.n !== "string") return null;

    const name = entry.n.replace(/[\\/]+$/, "");
    if (!name) return folderSource;

    // If folderSource already ends with the name, it's the full path
    if (folderSource.endsWith(name)) {
        return folderSource;
    }

    return path.join(folderSource, name);
}

function getCachedIcon(fullPath) {
    const entry = iconCache.get(fullPath);
    if (!entry) return null;
    if (entry.expiresAt < Date.now()) {
        iconCache.delete(fullPath);
        return null;
    }
    return entry.dataUrl;
}

function setCachedIcon(fullPath, dataUrl) {
    iconCache.set(fullPath, {
        dataUrl,
        expiresAt: Date.now() + CACHE_TTL_MS,
    });
}

function extractWindowsIcon(fullPath) {
    if (process.platform !== "win32") return null;
    if (!fs.existsSync(fullPath)) return null;
    if (!fs.existsSync(ICON_EXTRACTOR_BINARY)) {
        pluginApi?.log?.("hfs-windows-icons: Icon extractor binary not found:", ICON_EXTRACTOR_BINARY);
        return null;
    }

    try {
        const output = child_process.execFileSync(ICON_EXTRACTOR_BINARY, [fullPath], {
            encoding: "utf8",
            maxBuffer: 20 * 1024 * 1024,
            timeout: REQUEST_TIMEOUT_MS,
        }).trim();

        if (!output) return null;
        if (!output.startsWith("data:image/png;base64,")) return null;

        return output;
    } catch (error) {
        pluginApi?.log?.("hfs-windows-icons: failed to extract icon for", fullPath, error?.message || error);
        return null;
    }
}
