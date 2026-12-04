import "./web-components/sel-questionnaire.js";
import "./web-components/sel-table.js";
import "./web-components/ui-sa-collection-editor.js";
import "./web-components/ui-sa-icon-picker.js";
import "./web-components/ui-sa-image-upload.js";
import "./web-components/ui-sa-sidebar.js";

import "@ui-sdk/web/alert-dialog";
import "@ui-sdk/web/carousel";
import "@ui-sdk/web/collapsible";
import "@ui-sdk/web/command";
import "@ui-sdk/web/dialog";
import "@ui-sdk/web/menu";
import "@ui-sdk/web/menubar";
import "@ui-sdk/web/otp-input";
import "@ui-sdk/web/popover";
import "@ui-sdk/web/scroll-area";
import "@ui-sdk/web/slider";
import "@ui-sdk/web/tabs";
import "@ui-sdk/web/toast";
import "@ui-sdk/web/toggle";
import "@ui-sdk/web/toolbar";
// Must precede @ui-sdk/web/tooltip so the workaround patches ui-tooltip-trigger before customElements.define().
import "./workarounds/tooltip-trigger-type.js";
import "@ui-sdk/web/tooltip";

import "./image.js";

import { alertDialog } from "./wrappers/alert-dialog.js";
import { toast } from "./wrappers/toast.js";

const stellarAdmin = { alertDialog, toast };

const page = /** @type {Window & { stellarAdmin?: typeof stellarAdmin }} */ (window);

if (page.stellarAdmin) {
  console.warn("stellar-admin-ui: window.stellarAdmin is already defined and will be overwritten.");
}

page.stellarAdmin = stellarAdmin;
