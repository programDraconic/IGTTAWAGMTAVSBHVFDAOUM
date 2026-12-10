mergeInto(LibraryManager.library, {
  ShowPhoneControls: function (visible) {
    if (window.setPhoneControlsVisible) window.setPhoneControlsVisible(!!visible);
  }
});
