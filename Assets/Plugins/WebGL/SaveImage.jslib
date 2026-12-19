mergeInto(LibraryManager.library, {
  // 웹에서 이미지 파일로 내려받기
  DownloadPng: function (data, length, fileName) {
    var blob = new Blob([HEAPU8.slice(data, data + length)], { type: "image/png" });
    var link = document.createElement("a");
    link.href = URL.createObjectURL(blob);
    link.download = UTF8ToString(fileName);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(function () { URL.revokeObjectURL(link.href); }, 1000);
  }
});
