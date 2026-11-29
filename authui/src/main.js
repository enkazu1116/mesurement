import firebase from "firebase/compat/app";
import "firebase/compat/auth";
import * as firebaseui from "firebaseui";
import * as ciap from "gcip-iap";

const API_KEY = "AIzaSyAWAZoQ5aFvsTXy5Zw9wPXJgiANq2ZU_hQ";
const AUTH_DOMAIN = "mesurement-system.firebaseapp.com";
const PROJECT_TENANT = "_885788192522";

const yearEl = document.getElementById("year");
if (yearEl) {
  yearEl.textContent = String(new Date().getFullYear());
}

const alertEl = document.getElementById("alert");
function showAlert(message) {
  if (!alertEl) return;
  alertEl.hidden = !message;
  alertEl.textContent = message || "";
}

const signInOptions = [
  {
    provider: "google.com",
    fullLabel: "Google で続行",
    customParameters: {
      prompt: "select_account",
    },
  },
  {
    provider: firebase.auth.EmailAuthProvider.PROVIDER_ID,
    requireDisplayName: false,
    disableSignUp: {
      // 本番でもサインインは許可。自己登録は管理者経由を想定して無効化。
      status: true,
      adminEmail: "kazuki.endo.favoreng@gmail.com",
    },
  },
];

const tenantConfig = {
  displayName: "MeasurementSystem",
  buttonColor: "#0ea5e9",
  iconUrl:
    "https://www.gstatic.com/firebasejs/ui/2.0.0/images/auth/anonymous.png",
  signInFlow: "redirect",
  signInOptions,
  tosUrl: undefined,
  privacyPolicyUrl: undefined,
};

const configs = {
  [API_KEY]: {
    authDomain: AUTH_DOMAIN,
    displayMode: "optionFirst",
    callbacks: {
      signInUiShown: () => {
        showAlert("");
      },
      beforeSignInSuccess: (user) => Promise.resolve(user),
    },
    // IAP はプロジェクト級テナント ID `_<PROJECT_NUMBER>` を渡すことがある。
    tenants: {
      _: tenantConfig,
      [PROJECT_TENANT]: tenantConfig,
      "*": tenantConfig,
    },
  },
};

try {
  const handler = new firebaseui.auth.FirebaseUiHandler(
    "#firebaseui-auth-container",
    configs,
  );
  const ciapInstance = new ciap.Authentication(handler);
  ciapInstance.start();
} catch (error) {
  console.error(error);
  showAlert(
    "ログイン画面の初期化に失敗しました。時間をおいて再度お試しください。",
  );
}
