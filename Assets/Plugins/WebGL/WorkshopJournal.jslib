mergeInto(LibraryManager.library, {
  CW_SaveShift: function (ptr) {
    if (window.ClockWorkJournal) window.ClockWorkJournal.save(UTF8ToString(ptr));
  },
  CW_ShiftClock: function (ms) {
    if (window.ClockWorkJournal) window.ClockWorkJournal.clock(ms);
  }
});
