# 角色与场景

美术素材使用内置图像生成工具制作。下方按实际交付画面整理了英文提示词，供后续调整或重新生成时参考。除霜隙角色外其余五段为根据成图整理的复现描述。仓库中的 PNG、JPEG 与 WebP 已可直接使用，构建时无需调用生成服务。

- 霜隙以项目作者指定的自定义「Codex 龙娘」桌宠为参考，保留白卷发、蓝角、终端发夹、花饰与龙尾。原桌宠的设计说明提到 [ZipZipPipe 发布的社区三视图](https://www.bilibili.com/opus/1238613841710940181)。这里采用新的冰晶姿势，未收录原桌宠素材表或三视图。
- 潮汐以大肥鱼和蓝发海洋女仆为灵感。星轨用异色瞳、月牙和四芒星表现哈吉米。插画与动效均在本项目中单独制作。
- 角色动作由 [Actor.cs](../windows/Actor.cs)、[鲸鱼 SVG](../dsh/whale.svg) 与 [星轨模板](sky.template.svg) 实现。眨眼、尾部转轴和星光坐标依赖现有姿势。替换角色后应一起校准。

## 霜隙

### [frost.png](../media/frost.png)

Use case: identity-preserve. Image 1 is the user's own existing custom desktop pet sprite pose sheet for identity reference only. Redraw that ONE silver curly-haired chibi dragon girl in a new magical pose, a splendid premium full-color 2D anime game illustration, as an ice elemental version of herself. Keep her immediately recognizable sweet chibi face, large clear sapphire eyes with iridescent highlights, silvery white loose curly long hair and single ahoge curl above her head, twin small curved blue-tipped dragon horns, viewer LEFT blue little terminal key-shaped clip with >_ symbol, viewer RIGHT white ornamental snow rosette clip, blue bows, both long puffed sleeves, fully clothed in her white frilled dress, pen pocket, fluffy slippers and pale blue scaly curling dragon tail. Introduce a short midnight blue star-pattern capelet with frosted silver trim, translucent tiny crystal spines to the tail and several snowflake-shaped details in the hem. She is floating, knees bent, in a dynamic seated pose facing slightly LEFT, giving viewer a quiet confident amused smile. One hand raised palm-up on viewer LEFT, conjuring a single bright floating faceted cyan ice crystal star just over her hand, the other hand gathering her cape. Long curls billow to the right. Blue rim light, beautiful cel shading and elegant high-detail crisp linework, strong darks in cape contrasting snowy whites, face well lit and very readable, stylized proportions like original. Extremely polished charming illustration, bold clear silhouette even at 250px, spectacular hair. Square 1280x1280. Depict a SINGLE full-body character, only one pose, isolated real transparent alpha, with small margin all around, not a sheet. Include all tips, horns, hair, star, tail and feet, no cropping. No background, no ground, no distant particles, no watermarks, no border or text except the key clip symbol.

### [glacier.jpg](../media/glacier.jpg)

Ultrawide cinematic painted anime environment. A midnight frozen lake mirrors a sharp ridge of snow-covered mountains. A turquoise aurora winds across the deep navy sky. Frame the outer left bank with translucent angular glacial crystals and the far right with sheer ice cliffs. Thin silvery cracks cross the frozen surface. Keep the middle quiet and open for a character. No figures or typography.

## 潮汐

### [tide.png](../media/tide.png)

A joyful original chibi sea maid riding a very round, smiling indigo whale. A frilly navy-and-white dress, tiny sailor bonnet with a jellyfish ornament, gold anchor clips and long wavy blue twin tails tipped with turquoise. She leans forward hugging the whale with both arms. The broad soft cream belly, shiny eye and large translucent aqua flukes are all visible. Polished game illustration with clean ink contours, warm facial light and luminous water reflections. Full silhouette facing left, landscape composition, real transparent background, no text.

### [reef.jpg](../media/reef.jpg)

Wide underwater anime fantasy landscape. The sun breaks through a rippling turquoise surface on the upper right. Ancient sunken arches and translucent jellyfish line the left edge. Distant columns on the right, delicate orange corals in the bottom corners, a calm deep-blue open water column in the middle. Soft caustics, convincing atmospheric depth, no people or words.

## 星轨

### [nova.png](../media/nova.png) · [nova.webp](../media/nova.webp)

One original chibi space-faring cat girl sitting sideways on a slender brass crescent moon. Short indigo hair tipped with pink, fluffy purple ears and a big curled striped tail. One sapphire eye and one honey-gold eye. A playful smile, a deep violet sailor jacket, loose flight trousers, white gloves, plum high-top boots and small golden star-chart ornaments. She holds up a glowing four-point star over her left-side palm. Sharp, luminous anime illustration. Keep the whole moon and all limbs inside the square canvas. Transparent background, no writing.

### [orbit.jpg](../media/orbit.jpg) · [orbit.webp](../media/orbit.webp)

A violet night over an ornate hilltop observatory, warm brass telescope on the far left, ringed planet in the upper left, distant nebulae and a luminous rose horizon over violet clouds. Hairline golden celestial orbits sweep in from the edges. Preserve a generous area of dark, uncluttered sky in the center for a floating character. Wide painted game background, no characters or typography.
