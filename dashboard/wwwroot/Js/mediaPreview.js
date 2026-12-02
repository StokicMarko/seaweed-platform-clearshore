// Each file input owns its temporary preview URLs.
const previews = new Map();

export function createPreviews(input) {
    releasePreview(input);

    const urls = Array.from(input.files).map(file =>
        URL.createObjectURL(file));

    previews.set(input, urls);

    return urls;
}

export function releasePreview(input) {
    const urls = previews.get(input);

    if (urls) {
        urls.forEach(url => URL.revokeObjectURL(url));
        previews.delete(input);
    }
}

// Clean up when navigation removes the input.
const observer = new MutationObserver(() => {
    for (const input of previews.keys()) {
        if (!input.isConnected) {
            releasePreview(input);
        }
    }
});

observer.observe(document.documentElement, {
    childList: true,
    subtree: true
});
