mergeInto(LibraryManager.library, {
  // Pass the browser's civil time to Unity even when IL2CPP only has UTC.
  TLM_LocalMilliseconds: function () {
    var now = new Date();
    return now.getTime() - now.getTimezoneOffset() * 60000;
  }
});
