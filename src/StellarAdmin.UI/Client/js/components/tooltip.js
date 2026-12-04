// Must precede @ui-sdk/web/tooltip so the workaround patches ui-tooltip-trigger before customElements.define().
import "../workarounds/tooltip-trigger-type.js";
import "@ui-sdk/web/tooltip";
