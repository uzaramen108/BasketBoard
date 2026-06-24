mergeInto(LibraryManager.library, {
    
    // 1. JSON 문자열을 받아서 웹 브라우저 다운로드 실행
    DownloadJsonFromWebGL: function (fileNamePtr, jsonContentPtr) {
        var fileName = UTF8ToString(fileNamePtr);
        var jsonContent = UTF8ToString(jsonContentPtr);

        var blob = new Blob([jsonContent], { type: "application/json" });
        var url = URL.createObjectURL(blob);
        
        var a = document.createElement("a");
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
    },

    // 2. 숨겨진 파일 선택 창(Input)을 열고, 선택된 파일의 내용을 유니티로 전송
    UploadJsonFromWebGL: function (objectNamePtr, methodNamePtr) {
        var objectName = UTF8ToString(objectNamePtr);
        var methodName = UTF8ToString(methodNamePtr);

        var input = document.createElement("input");
        input.type = "file";
        input.accept = ".json";
        input.style.display = "none";
        
        input.onchange = function (event) {
            var file = event.target.files[0];
            if (!file) return;
            
            var reader = new FileReader();
            reader.onload = function (e) {
                var content = e.target.result;
                // 유니티의 ProcessImportedJson 함수를 호출하여 데이터 전달
                SendMessage(objectName, methodName, content);
            };
            reader.readAsText(file);
        };
        
        document.body.appendChild(input);
        input.click();
        document.body.removeChild(input);
    }
});