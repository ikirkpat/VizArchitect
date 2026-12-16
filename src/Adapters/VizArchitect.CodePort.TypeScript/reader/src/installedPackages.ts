import * as fs from "fs";
import * as path from "path";

const packageFileName = "package.json";
const packagesFolderName = "node_modules";

interface PackageManifest {
  dependencies?: Record<string, string>;
  devDependencies?: Record<string, string>;
}

/**
 * The packages the folder's `package.json` depends on (dependencies and dev dependencies) that
 * aren't installed in a `node_modules` folder here or above, where Node would look for them. Empty
 * when the folder has no `package.json`.
 */
export function missingPackages(folder: string): string[] {
  const manifestPath = path.join(folder, packageFileName);
  if (!fs.existsSync(manifestPath)) {
    return [];
  }

  const manifest = JSON.parse(fs.readFileSync(manifestPath, "utf8")) as PackageManifest;
  const names = Object.keys({ ...manifest.dependencies, ...manifest.devDependencies });
  return names.filter(name => !isInstalled(name, folder)).sort();
}

function isInstalled(name: string, folder: string): boolean {
  let current = folder;
  while (true) {
    if (fs.existsSync(path.join(current, packagesFolderName, name, packageFileName))) {
      return true;
    }

    const parent = path.dirname(current);
    if (parent === current) {
      return false;
    }

    current = parent;
  }
}
