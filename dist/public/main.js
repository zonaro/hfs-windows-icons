"use strict";


{


    HFS.onEvent("entryIcon", ({ entry, def }) => {
        // Check for custom icon first
        if (entry?.icon && typeof entry.icon === "string" && entry.icon.startsWith("data:image/png;base64,")) {
            return HFS.h("img", {
                src: entry.icon,
                alt: "Icon",
                class: "icon",

            });
        }


    });
}
