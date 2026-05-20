import { fileURLToPath } from 'url';
import path from 'path';
import fs from 'fs';

const postBuildCommands = () => {
  // Get the current file's directory
  const __filename = fileURLToPath(import.meta.url);
  const __dirname = path.dirname(__filename);

  // Define the source and destination paths
  const src = path.join(__dirname, '..', '..','wwwroot', 'vue', 'index.html');
  const destDir = path.join(__dirname, '..', 'Pages', 'Shared', 'Components', 'VueInject');
  const dest = path.join(destDir, 'Default.cshtml');

  // Create the destination directory if it doesn't exist
  if (!fs.existsSync(destDir)) {
    fs.mkdirSync(destDir, { recursive: true });
  }

  // Move and rename the file
  fs.rename(src, dest, (err) => {
    if (err) throw err;
    console.log(`index.html moved to ${dest}`);
  });
}

export default postBuildCommands;
