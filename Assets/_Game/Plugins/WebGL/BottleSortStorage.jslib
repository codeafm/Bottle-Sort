mergeInto(LibraryManager.library, {
    BottleSortReadSave: function () {
        var text = window.bottleSortSave || '';
        var size = lengthBytesUTF8(text) + 1;
        var buffer = _malloc(size);
        stringToUTF8(text, buffer, size);
        return buffer;
    },

    BottleSortWriteSave: function (json) {
        window.bottleSortSave = UTF8ToString(json);
        if (window.bottleSortQueueSave) window.bottleSortQueueSave();
    },

    BottleSortDeleteSave: function () {
        window.bottleSortSave = '';
        if (window.bottleSortQueueSave) window.bottleSortQueueSave();
    },

    BottleSortFlushSave: function () {
        if (window.bottleSortFlushSave) window.bottleSortFlushSave();
    }
});
