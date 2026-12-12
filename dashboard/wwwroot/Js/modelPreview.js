import "https://unpkg.com/@google/model-viewer@4.1.0/dist/model-viewer.min.js";

const startViews = new WeakMap();

document.addEventListener("error", event => {
    if (event.target instanceof Element && event.target.matches("model-viewer")) {
        event.target.closest(".model-frame")?.classList.add("model-failed");
    }
}, true);

function viewer(frame) {
    return frame.querySelector("model-viewer");
}

export function rememberStartView(frame) {
    const model = viewer(frame);

    const remember = () => {
        const orbit = model.getCameraOrbit();
        startViews.set(frame, `${orbit.theta}rad ${orbit.phi}rad ${orbit.radius}m`);
    };

    if (model.loaded) {
        remember();
    } else {
        model.addEventListener("load", remember, { once: true });
    }
}

export function zoom(frame, steps) {
    viewer(frame).zoom(steps);
}

export function resetView(frame) {
    const model = viewer(frame);

    model.resetTurntableRotation(0);
    model.fieldOfView = "auto";
    model.cameraOrbit = startViews.get(frame) ?? "auto auto auto";
    model.jumpCameraToGoal();
}

export async function toggleFullScreen(frame) {
    if (document.fullscreenElement) {
        await document.exitFullscreen();
    } else {
        await frame.requestFullscreen();
    }
}
