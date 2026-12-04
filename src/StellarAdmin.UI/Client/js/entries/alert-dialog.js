import "@ui-sdk/web/alert-dialog";

import { alertDialog } from "../wrappers/alert-dialog.js";

const page = /** @type {Window & { stellarAdmin?: Record<string, unknown> }} */ (window);
page.stellarAdmin ??= {};
page.stellarAdmin.alertDialog = alertDialog;
