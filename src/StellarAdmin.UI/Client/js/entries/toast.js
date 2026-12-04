import "@ui-sdk/web/toast";

import { toast } from "../wrappers/toast.js";

const page = /** @type {Window & { stellarAdmin?: Record<string, unknown> }} */ (window);
page.stellarAdmin ??= {};
page.stellarAdmin.toast = toast;
