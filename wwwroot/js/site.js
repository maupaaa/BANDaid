// Sign in / Register dialogs.
// Every link with data-open-dialog="<id>" opens that <dialog>. Without JS the link
// simply goes to the standalone page (/Account/Login or /Account/Register).
(function () {
    var albumSearch = document.getElementById("album-search");
    var albumSelect = document.getElementById("AlbumId");
    var noAlbumMatches = document.getElementById("album-search-empty");

    if (albumSearch && albumSelect) {
        albumSearch.addEventListener("input", function () {
            var query = albumSearch.value.trim().toLocaleLowerCase();
            var matches = 0;

            Array.from(albumSelect.options).forEach(function (option, index) {
                if (index === 0) return;
                option.hidden = !option.text.toLocaleLowerCase().includes(query);
                if (!option.hidden) matches++;
            });

            if (albumSelect.selectedOptions.length && albumSelect.selectedOptions[0].hidden) {
                albumSelect.selectedIndex = 0;
            }
            if (noAlbumMatches) noAlbumMatches.hidden = matches > 0;
        });
    }

    function openDialog(id) {
        var dialog = document.getElementById(id);
        if (!dialog || typeof dialog.showModal !== "function") return false;

        document.querySelectorAll("dialog[open]").forEach(function (d) { d.close(); });
        dialog.showModal();
        return true;
    }

    document.addEventListener("click", function (event) {
        var opener = event.target.closest("[data-open-dialog]");
        if (opener) {
            if (openDialog(opener.getAttribute("data-open-dialog"))) {
                event.preventDefault();
            }
            return;
        }

        if (event.target.closest("[data-close-dialog]")) {
            var parent = event.target.closest("dialog");
            if (parent) parent.close();
            return;
        }

        // Click on the dimmed area around the card closes the dialog.
        if (event.target.tagName === "DIALOG" && event.target.classList.contains("auth-dialog")) {
            event.target.close();
        }
    });
})();
