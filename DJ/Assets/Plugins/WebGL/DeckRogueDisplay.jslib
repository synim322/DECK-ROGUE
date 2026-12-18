mergeInto(LibraryManager.library, {
  DeckRogue_FitCanvas: function () {
    try {
      var canvas = document.querySelector("#unity-canvas");
      if (!canvas)
        canvas = document.querySelector("canvas");
      if (!canvas || !canvas.style)
        return;
      canvas.style.width = "100%";
      canvas.style.height = "100%";
      if (typeof window !== "undefined" && window.dispatchEvent)
        window.dispatchEvent(new Event("resize"));
    } catch (e) {}
  }
});
