import Foundation
import AppKit

let folder = URL(fileURLWithPath: CommandLine.arguments[1])
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
let image = NSImage(size: NSSize(width: 1024, height: 1024))
image.lockFocus()
NSColor(calibratedRed: 0.286, green: 0.380, blue: 0.910, alpha: 1).setFill()
NSBezierPath(roundedRect: NSRect(x: 24, y: 24, width: 976, height: 976), xRadius: 216, yRadius: 216).fill()
let grid = NSBezierPath()
for i in 0...8 {
    let c = CGFloat(160 + 88 * i)
    grid.move(to: NSPoint(x: c, y: 160)); grid.line(to: NSPoint(x: c, y: 864))
    grid.move(to: NSPoint(x: 160, y: c)); grid.line(to: NSPoint(x: 864, y: c))
}
NSColor.white.withAlphaComponent(0.15).setStroke()
grid.lineWidth = 3; grid.stroke()
let shape = NSBezierPath(rect: NSRect(x: 248, y: 336, width: 528, height: 352))
NSColor.white.withAlphaComponent(0.24).setFill(); shape.fill()
NSColor.white.setStroke(); shape.lineWidth = 15; shape.stroke()
NSColor.white.setFill()
for x in [248, 776] {
    for y in [336, 688] {
        NSBezierPath(ovalIn: NSRect(x: x - 29, y: y - 29, width: 58, height: 58)).fill()
    }
}
image.unlockFocus()

for size in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let pixels = size * scale
        let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: pixels, pixelsHigh: pixels,
                                  bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true,
                                  isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
        NSGraphicsContext.current?.imageInterpolation = .high
        image.draw(in: NSRect(x: 0, y: 0, width: pixels, height: pixels))
        NSGraphicsContext.restoreGraphicsState()
        let name = "icon_\(size)x\(size)\(scale == 2 ? "@2x" : "").png"
        try rep.representation(using: .png, properties: [:])!.write(to: folder.appendingPathComponent(name))
    }
}
