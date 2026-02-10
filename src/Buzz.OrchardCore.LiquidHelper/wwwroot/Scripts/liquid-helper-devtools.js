(function () {
    'use strict';

    var container = document.getElementById('liquid-helper-devtools');
    if (!container) return;

    var raw = container.getAttribute('data-content-type');
    if (!raw) return;

    var data;
    try {
        data = JSON.parse(raw);
    } catch (e) {
        return;
    }

    var btnJson = document.getElementById('btn-copy-json');
    var btnLiquid = document.getElementById('btn-generate-liquid');

    function copyToClipboard(text, btn) {
        var originalHtml = btn.innerHTML;
        navigator.clipboard.writeText(text).then(function () {
            btn.innerHTML = '<i class="fa-solid fa-check"></i> Copied!';
            setTimeout(function () {
                btn.innerHTML = originalHtml;
            }, 1500);
        });
    }

    function buildJson() {
        var output = {
            ContentType: data.contentType,
            Parts: []
        };

        for (var i = 0; i < data.parts.length; i++) {
            var part = data.parts[i];
            var partOut = {
                PartName: part.partName,
                PartType: part.partType,
                Properties: part.properties || [],
                Fields: []
            };

            for (var j = 0; j < part.fields.length; j++) {
                var field = part.fields[j];
                partOut.Fields.push({
                    FieldName: field.fieldName,
                    FieldType: field.fieldType,
                    Properties: field.properties
                });
            }

            output.Parts.push(partOut);
        }

        return JSON.stringify(output, null, 2);
    }

    function toCamelCase(str) {
        return str.charAt(0).toLowerCase() + str.slice(1);
    }

    function buildLiquid() {
        var lines = [];
        lines.push('comment');
        lines.push('    ' + data.contentType + ' — ' + window.location.pathname);
        lines.push('endcomment');
        lines.push('assign content = Model.ContentItem.Content');

        for (var i = 0; i < data.parts.length; i++) {
            var part = data.parts[i];
            var partVar = toCamelCase(part.partName);

            lines.push('');
            lines.push('assign ' + partVar + ' = content.' + part.partName);

            if (part.properties && part.properties.length > 0) {
                for (var p = 0; p < part.properties.length; p++) {
                    var partProp = part.properties[p];
                    var partPropVar = toCamelCase(part.partName) + partProp;
                    lines.push('assign ' + partPropVar + ' = ' + partVar + '.' + partProp);
                }
            }

            for (var j = 0; j < part.fields.length; j++) {
                var field = part.fields[j];

                for (var k = 0; k < field.properties.length; k++) {
                    var prop = field.properties[k];
                    var varName = toCamelCase(field.fieldName) + prop;
                    lines.push('assign ' + varName + ' = ' + partVar + '.' + field.fieldName + '.' + prop);
                }
            }
        }

        return '{%- liquid\n    ' + lines.join('\n    ') + '\n-%}';
    }

    if (btnJson) {
        btnJson.addEventListener('click', function (e) {
            e.preventDefault();
            copyToClipboard(buildJson(), btnJson);
        });
    }

    if (btnLiquid) {
        btnLiquid.addEventListener('click', function (e) {
            e.preventDefault();
            copyToClipboard(buildLiquid(), btnLiquid);
        });
    }
})();
