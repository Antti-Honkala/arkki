import CoreGraphics
import Foundation

let directory = URL(fileURLWithPath: "tests/Arkki.Tests/Data/Pdf", isDirectory: true)
let quartz = directory.appendingPathComponent("quartz-links.pdf")
var bounds = CGRect(x: 0, y: 0, width: 200, height: 200)
let context = CGContext(quartz as CFURL, mediaBox: &bounds, nil)!

context.beginPDFPage(nil)
let link = CGRect(x: 20, y: 40, width: 120, height: 16)
context.stroke(link)
context.setURL(URL(string: "https://example.com/arkki")! as CFURL, for: link)
context.endPDFPage()
context.closePDF()

