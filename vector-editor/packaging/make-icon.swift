import AppKit

let folder = URL(fileURLWithPath: CommandLine.arguments[1])
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
let image = NSImage(size: NSSize(width: 1024, height: 1024))
image.lockFocus()

let tile = NSBezierPath(roundedRect: NSRect(x: 24, y: 24, width: 976, height: 976), xRadius: 216, yRadius: 216)
NSColor.white.setFill()
tile.fill()
NSColor(white: 0.82, alpha: 1).setStroke()
tile.lineWidth = 10
tile.stroke()

let vertices = [NSPoint(x: 244, y: 320), NSPoint(x: 563, y: 772), NSPoint(x: 794, y: 363)]
let figure = NSBezierPath()
figure.move(to: vertices[0])
figure.line(to: vertices[1])
figure.line(to: vertices[2])
figure.close()

NSColor(white: 0.93, alpha: 1).setFill()
figure.fill()
NSColor(white: 0.17, alpha: 1).setStroke()
figure.lineJoinStyle = .round
figure.lineWidth = 24
figure.stroke()
NSColor(white: 0.17, alpha: 1).setFill()
for point in vertices {
    NSBezierPath(ovalIn: NSRect(x: point.x - 33, y: point.y - 33, width: 66, height: 66)).fill()
}
image.unlockFocus()

for size in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let pixels = size * scale
        let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: pixels, pixelsHigh: pixels,
                                     bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true,
                                     isPlanar: false, colorSpaceName: .deviceRGB,
                                     bytesPerRow: 0, bitsPerPixel: 0)!
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
        NSGraphicsContext.current?.imageInterpolation = .high
        image.draw(in: NSRect(x: 0, y: 0, width: pixels, height: pixels))
        NSGraphicsContext.restoreGraphicsState()
        let suffix = scale == 2 ? "@2x" : ""
        let name = "icon_\(size)x\(size)\(suffix).png"
        try bitmap.representation(using: .png, properties: [:])!.write(to: folder.appendingPathComponent(name))
    }
}
