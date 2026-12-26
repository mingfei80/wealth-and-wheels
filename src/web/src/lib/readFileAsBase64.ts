/** The API takes files as base64 inside JSON. */
export function readFileAsBase64(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      // "data:text/csv;base64,<content>"
      const url = typeof reader.result === 'string' ? reader.result : '';
      resolve(url.slice(url.indexOf(',') + 1));
    };
    reader.onerror = () => {
      reject(new Error(`${file.name} can’t be read.`));
    };
    reader.readAsDataURL(file);
  });
}
