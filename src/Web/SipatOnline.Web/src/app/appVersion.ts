// the version of this deploy, set by the pipeline when the page is built (deploy/scripts/deploy-vm.sh); empty when run locally
export const appVersion = ((import.meta.env.VITE_APP_VERSION as string | undefined) ?? '').trim();
